using System.Collections;
using System.Collections.Generic;
using ArthurCoeurDePierre;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Fait le lien entre votre moteur (GameEngine, BotAI) et l'affichage Unity.
    /// Le moteur décide de tout ; ce script traduit chacun de ses événements en mouvement,
    /// effet et son, puis remet l'affichage à jour.
    /// </summary>
    public class BattleController : MonoBehaviour, IBoardPositions
    {
        [Header("Duel rapide")]
        public ChampionId playerChampion = ChampionId.Arthur;
        public ChampionId botChampion = ChampionId.Joao;
        public BotDifficulty difficulty = BotDifficulty.Chevalier;

        [Header("Rythme")]
        [Tooltip("Pause entre deux actions de l'adversaire, en secondes.")]
        public float botStepDelay = 0.75f;

        // Disposition sur un écran de référence 1920 × 1080, origine au centre.
        const float BotRowY = 270f, PlayerRowY = 0f, SlotSpacing = 205f, HandY = -400f;
        static readonly Vector2 DeckPos = new Vector2(830f, -400f);
        static readonly Vector2 BotHandPos = new Vector2(0f, 480f);
        static readonly Vector2 CenterPos = new Vector2(0f, 135f);

        GameEngine engine;
        Fx fx;
        CardFx cardFx;
        readonly List<GameEvent> pending = new List<GameEvent>();

        RectTransform world, boardLayer, handLayer, fxLayer, uiLayer, botHandLayer;
        Motion worldMotion;
        readonly UnitView[] playerSlots = new UnitView[5];
        readonly UnitView[] botSlots = new UnitView[5];
        HeartView playerHeart, botHeart;
        Text messageText, deckText, bannerText;
        CanvasGroup messageGroup, bannerGroup, previewGroup;
        Image preview, endTurnImage;
        Button endTurnButton;
        GameObject gameOverPanel;
        Text gameOverText;

        readonly Dictionary<string, CardView> hand = new Dictionary<string, CardView>();
        readonly List<CardView> handOrder = new List<CardView>();
        CardView hovered;
        UnitView selectedAttacker;
        PendingPlay targeting;
        bool busy;
        float messageTimer, previewAlpha;

        sealed class PendingPlay
        {
            public CardView view;
            public int slot = -1;
            public bool enemySide;
            public int min, max;
            public bool infogeek;
            public readonly List<int> picks = new List<int>();
        }

        // ------------------------------------------------------------------ démarrage

        GameObject uiCanvas;
        System.Action returnToMenu;

        void Awake()
        {
            EnsureEventSystem();
            if (AudioManager.Instance == null) new GameObject("Audio").AddComponent<AudioManager>();
        }

        void Start()
        {
            // sans menu dans la scène, on lance directement un duel avec les réglages de l'Inspector
            if (FindAnyObjectByType<MainMenu>() == null) BeginDuel(playerChampion, botChampion, difficulty, null);
        }

        /// <summary>Lance un duel rapide. onMenu est appelé quand le joueur revient au menu (null = pas de bouton Menu).</summary>
        public void BeginDuel(ChampionId player, ChampionId bot, BotDifficulty level, System.Action onMenu)
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            playerChampion = player;
            botChampion = bot;
            difficulty = level;
            returnToMenu = onMenu;
            if (uiCanvas != null) Destroy(uiCanvas);
            hand.Clear(); handOrder.Clear();
            hovered = null;
            BuildUi();
            StartDuel();
        }

        void GoToMenu()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            AudioManager.StopMusic();
            AudioManager.Play("Click");
            if (uiCanvas != null) Destroy(uiCanvas);
            uiCanvas = null;
            engine = null;
            if (returnToMenu != null) returnToMenu();
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        void StartDuel()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            foreach (var v in handOrder) if (v != null) Destroy(v.gameObject);
            hand.Clear(); handOrder.Clear();
            selectedAttacker = null; targeting = null; busy = false;
            gameOverPanel.SetActive(false);

            engine = new GameEngine();
            engine.EventRaised += e => pending.Add(e);
            pending.Clear();
            engine.StartMatch(new CombatSetupConfig
            {
                Mode = GameModeKind.QuickDuel10,
                Difficulty = difficulty,
                PlayerChampion = playerChampion,
                BotChampion = botChampion,
                PlayerDisplayName = "Vous",
                BotDisplayName = ChampionName(botChampion)
            });

            foreach (var s in playerSlots) s.SetUnit(null);
            foreach (var s in botSlots) s.SetUnit(null);
            AudioManager.PlayMusic(ChampionName(playerChampion));
            StartCoroutine(PresentThenContinue());
        }

        static string ChampionName(ChampionId c) { return c.ToString(); }
        static string ChampionKey(ChampionId c) { return c.ToString().ToLowerInvariant(); }

        // ------------------------------------------------------------------ construction de l'interface

        void BuildUi()
        {
            var canvasGo = new GameObject("Interface du duel", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)canvasGo.transform;
            uiCanvas = canvasGo;

            world = Ui.Stretch("Monde", root);
            worldMotion = world.gameObject.AddComponent<Motion>();
            worldMotion.tiltFromVelocity = 0f;

            var bg = Ui.Image("Plateau", world, Vector2.zero, Vector2.zero, new Color(0.8f, 0.8f, 0.8f),
                              Ui.Load("Arena/table_" + ChampionKey(playerChampion)), raycast: true);
            var bgRt = bg.rectTransform;
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.sizeDelta = new Vector2(80f, 80f);
            bg.gameObject.AddComponent<ClickCatcher>().battle = this;

            boardLayer = Ui.Stretch("Cases", world);
            Ui.Image("Bande adverse", boardLayer, new Vector2(1080f, 250f), new Vector2(0f, BotRowY), new Color(0f, 0f, 0f, 0.35f));
            Ui.Image("Bande joueur", boardLayer, new Vector2(1080f, 250f), new Vector2(0f, PlayerRowY), new Color(0f, 0f, 0f, 0.35f));
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * SlotSpacing;
                botSlots[i] = UnitView.Create(this, boardLayer, CampId.Bot, i, new Vector2(x, BotRowY));
                playerSlots[i] = UnitView.Create(this, boardLayer, CampId.Player, i, new Vector2(x, PlayerRowY));
            }
            botHeart = HeartView.Create(this, boardLayer, CampId.Bot, new Vector2(-760f, BotRowY), ChampionKey(botChampion), ChampionName(botChampion));
            playerHeart = HeartView.Create(this, boardLayer, CampId.Player, new Vector2(-760f, PlayerRowY - 20f), ChampionKey(playerChampion), "Vous (" + ChampionName(playerChampion) + ")");

            var deck = Ui.Image("Pioche", boardLayer, new Vector2(120f, 180f), DeckPos, Color.white, Ui.CardBack());
            deck.preserveAspect = true;
            deckText = Ui.Text("Cartes restantes", deck.transform, new Vector2(140f, 30f), new Vector2(0f, -108f), 18, Color.white);

            botHandLayer = Ui.Stretch("Main adverse", world);
            handLayer = Ui.Stretch("Main", world);
            fxLayer = Ui.Stretch("Effets", world);
            fx = new Fx(this, fxLayer, worldMotion);
            cardFx = new CardFx(fx, this);
            uiLayer = Ui.Stretch("Interface", root);

            preview = Ui.Image("Aperçu", uiLayer, new Vector2(260f, 390f), new Vector2(745f, -110f), Color.white);
            preview.preserveAspect = true;
            previewGroup = preview.gameObject.AddComponent<CanvasGroup>();
            previewGroup.alpha = 0f; previewGroup.blocksRaycasts = false;

            endTurnImage = Ui.Image("Fin du tour", uiLayer, new Vector2(230f, 74f), new Vector2(790f, 150f), new Color(0.35f, 0.28f, 0.18f), raycast: true);
            endTurnButton = endTurnImage.gameObject.AddComponent<Button>();
            endTurnButton.onClick.AddListener(OnEndTurnClicked);
            Ui.Text("Texte", endTurnImage.transform, new Vector2(230f, 74f), Vector2.zero, 26, Color.white).text = "FIN DU TOUR";

            messageText = Ui.Text("Message", uiLayer, new Vector2(1100f, 50f), CenterPos, 26, new Color(1f, 0.95f, 0.85f));
            messageGroup = messageText.gameObject.AddComponent<CanvasGroup>();
            messageGroup.alpha = 0f;

            bannerText = Ui.Text("Bandeau", uiLayer, new Vector2(1400f, 140f), CenterPos, 84, new Color(1f, 0.86f, 0.45f));
            bannerText.gameObject.AddComponent<Motion>();
            bannerGroup = bannerText.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;

            var panel = Ui.Image("Fin de partie", uiLayer, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.7f), raycast: true);
            panel.rectTransform.anchorMin = Vector2.zero; panel.rectTransform.anchorMax = Vector2.one;
            gameOverPanel = panel.gameObject;
            gameOverText = Ui.Text("Résultat", panel.transform, new Vector2(1200f, 160f), new Vector2(0f, 80f), 96, new Color(1f, 0.86f, 0.45f));
            bool hasMenu = returnToMenu != null;
            var again = Ui.Image("Rejouer", panel.transform, new Vector2(280f, 80f), new Vector2(hasMenu ? -160f : 0f, -80f), new Color(0.3f, 0.5f, 0.3f), raycast: true);
            again.gameObject.AddComponent<Button>().onClick.AddListener(StartDuel);
            again.gameObject.AddComponent<Motion>().tiltFromVelocity = 0f;
            again.gameObject.AddComponent<HoverPunch>();
            Ui.Text("Texte", again.transform, new Vector2(280f, 80f), Vector2.zero, 30, Color.white).text = "REJOUER";
            if (hasMenu)
            {
                var menu = Ui.Image("Menu", panel.transform, new Vector2(280f, 80f), new Vector2(160f, -80f), new Color(0.35f, 0.28f, 0.18f), raycast: true);
                menu.gameObject.AddComponent<Button>().onClick.AddListener(GoToMenu);
                menu.gameObject.AddComponent<Motion>().tiltFromVelocity = 0f;
                menu.gameObject.AddComponent<HoverPunch>();
                Ui.Text("Texte", menu.transform, new Vector2(280f, 80f), Vector2.zero, 30, Color.white).text = "MENU";

                // bouton discret pour quitter le duel en cours
                var quit = Ui.Image("Abandonner", uiLayer, new Vector2(170f, 46f), new Vector2(855f, 505f), new Color(0.12f, 0.1f, 0.1f, 0.8f), raycast: true);
                quit.gameObject.AddComponent<Button>().onClick.AddListener(GoToMenu);
                quit.gameObject.AddComponent<Motion>().tiltFromVelocity = 0f;
                quit.gameObject.AddComponent<HoverPunch>();
                Ui.Text("Texte", quit.transform, new Vector2(170f, 46f), Vector2.zero, 20, new Color(0.9f, 0.85f, 0.78f)).text = "Abandonner";
                quit.transform.SetSiblingIndex(0);
            }
            gameOverPanel.SetActive(false);
        }

        public Vector2 ScreenToBoard(Vector2 screen)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(world, screen, null, out local);
            return local;
        }

        // ------------------------------------------------------------------ boucle d'affichage

        void Update()
        {
            if (engine == null || uiCanvas == null) return;
            if (messageTimer > 0f) messageTimer -= Time.unscaledDeltaTime;
            messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, messageTimer > 0f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            bannerGroup.alpha = Mathf.MoveTowards(bannerGroup.alpha, 0f, Time.unscaledDeltaTime * 0.9f);
            previewGroup.alpha = Mathf.MoveTowards(previewGroup.alpha, previewAlpha, Time.unscaledDeltaTime * 8f);
            LayoutHand();

            bool myTurn = IsMyTurn();
            bool nothingLeft = myTurn && !AnyActionLeft();
            float pulse = nothingLeft ? 0.5f + 0.5f * Mathf.Sin(Time.time * 4f) : 0f;
            endTurnImage.color = myTurn
                ? Color.Lerp(new Color(0.55f, 0.42f, 0.2f), new Color(0.25f, 0.65f, 0.3f), nothingLeft ? 0.6f + 0.4f * pulse : 0f)
                : new Color(0.25f, 0.22f, 0.2f);
        }

        bool IsMyTurn()
        {
            return engine != null && !engine.IsGameOver && !busy && engine.ActiveCamp == CampId.Player;
        }

        bool AnyActionLeft()
        {
            string r;
            for (int i = 0; i < engine.Player.Hand.Count; i++)
                if (engine.CanPlayHandCard(CampId.Player, i, out r)) return true;
            foreach (var u in engine.Player.AliveUnits())
                if (u.CanDeclareAttack && (engine.GetValidAttackTargetSlots(CampId.Player, u.SlotIndex).Count > 0
                                           || engine.CanAttackHeart(CampId.Player, u.SlotIndex, out r)))
                    return true;
            return false;
        }

        void LayoutHand()
        {
            int n = handOrder.Count;
            if (n == 0) return;
            float spacing = Mathf.Min(150f, 950f / Mathf.Max(1, n));
            int hoverIdx = hovered != null ? handOrder.IndexOf(hovered) : -1;
            for (int i = 0; i < n; i++)
            {
                var v = handOrder[i];
                if (v.IsDragging || v.Leaving) continue;
                float t = i - (n - 1) / 2f;
                float x = t * spacing, y = HandY - t * t * 5f, rot = -t * 4f, scale = 1f;
                if (hoverIdx >= 0)
                {
                    if (i == hoverIdx) { y = HandY + 150f; rot = 0f; scale = 1.35f; }
                    else x += Mathf.Sign(i - hoverIdx) * 70f / Mathf.Abs(i - hoverIdx);
                }
                v.Motion.targetPos = new Vector2(x, y);
                v.Motion.targetRot = rot;
                v.Motion.targetScale = scale;
            }
        }

        // ------------------------------------------------------------------ mise à jour depuis l'état du moteur

        void RefreshAll()
        {
            for (int i = 0; i < 5; i++)
            {
                playerSlots[i].SetUnit(engine.Player.Slots[i]);
                botSlots[i].SetUnit(engine.Bot.Slots[i]);
            }
            playerHeart.SetHp(engine.Player.HeartHp, engine.Player.MaxHeartHp);
            botHeart.SetHp(engine.Bot.HeartHp, engine.Bot.MaxHeartHp);
            playerHeart.SetEnergy(engine.Player.Energy, engine.Player.MaxEnergy);
            botHeart.SetEnergy(engine.Bot.Energy, engine.Bot.MaxEnergy);
            deckText.text = engine.Player.DrawPile.Count + " cartes";
            RefreshHand(int.MaxValue);
            RefreshBotHand();
            RefreshPlayable();

            int lowest = Mathf.Min(engine.Player.HeartHp, engine.Bot.HeartHp);
            AudioManager.SetTension(Mathf.InverseLerp(18f, 6f, lowest));
        }

        void RefreshHand(int maxNew)
        {
            var inHand = new HashSet<string>();
            foreach (var c in engine.Player.Hand) inHand.Add(c.InstanceUid);

            for (int i = handOrder.Count - 1; i >= 0; i--)
            {
                var v = handOrder[i];
                if (!inHand.Contains(v.Card.InstanceUid))
                {
                    hand.Remove(v.Card.InstanceUid);
                    handOrder.RemoveAt(i);
                    if (!v.Leaving) Destroy(v.gameObject);
                }
            }

            int added = 0;
            var ordered = new List<CardView>();
            foreach (var c in engine.Player.Hand)
            {
                CardView v;
                if (!hand.TryGetValue(c.InstanceUid, out v))
                {
                    if (added >= maxNew) continue;
                    added++;
                    v = CardView.Create(this, handLayer, c);
                    v.Motion.Teleport(DeckPos, 0.6f, 10f);   // part de la pioche
                    hand[c.InstanceUid] = v;
                    AudioManager.Play("Draw");
                }
                ordered.Add(v);
            }
            handOrder.Clear();
            handOrder.AddRange(ordered);
            for (int i = 0; i < handOrder.Count; i++) handOrder[i].transform.SetSiblingIndex(i);
            if (hovered != null && handOrder.Contains(hovered)) hovered.transform.SetAsLastSibling();
        }

        void RefreshBotHand()
        {
            int n = engine.Bot.Hand.Count;
            while (botHandLayer.childCount > n) DestroyImmediate(botHandLayer.GetChild(botHandLayer.childCount - 1).gameObject);
            while (botHandLayer.childCount < n)
            {
                var img = Ui.Image("Dos", botHandLayer, new Vector2(70f, 105f), BotHandPos, Color.white, Ui.CardBack());
                img.preserveAspect = true;
            }
            for (int i = 0; i < n; i++)
            {
                float t = i - (n - 1) / 2f;
                var rt = (RectTransform)botHandLayer.GetChild(i);
                rt.anchoredPosition = BotHandPos + new Vector2(t * 48f, t * t * 2f);
                rt.localRotation = Quaternion.Euler(0f, 0f, 180f + t * 4f);
            }
        }

        void RefreshPlayable()
        {
            bool mine = IsMyTurn() && targeting == null;
            string r;
            foreach (var v in handOrder)
            {
                int idx = engine.Player.Hand.FindIndex(c => c.InstanceUid == v.Card.InstanceUid);
                v.Playable = mine && idx >= 0 && engine.CanPlayHandCard(CampId.Player, idx, out r);
            }
        }

        // ------------------------------------------------------------------ actions du joueur

        public bool CanDragCard(CardView v) { return IsMyTurn() && targeting == null && v.Playable; }

        public void OnCardHover(CardView v, bool on)
        {
            if (on)
            {
                if (hovered != v) AudioManager.Play("NavTick");
                hovered = v;
                v.transform.SetAsLastSibling();
                ShowPreview(v.Card.Def.Id);
            }
            else if (hovered == v)
            {
                hovered = null;
                HidePreview();
                int i = handOrder.IndexOf(v);
                if (i >= 0) v.transform.SetSiblingIndex(i);
            }
        }

        public void ShowPreview(string cardId)
        {
            preview.sprite = Ui.CardRecto(cardId);
            previewAlpha = 1f;
        }

        public void HidePreview() { previewAlpha = 0f; }

        public void OnCardDropped(CardView v, Vector2 boardPos)
        {
            CardDef def = v.Card.Def;
            if (boardPos.y < HandY + 170f) { AudioManager.Play("NavTick"); return; }   // relâchée dans la main : on annule

            var play = new PendingPlay { view = v };
            if (def.PlayKind == CardPlayKind.Unit)
            {
                play.slot = SlotUnder(playerSlots, boardPos);
                if (play.slot < 0) { Refuse(v, "Déposez l'unité sur une de vos cases."); return; }
                if (playerSlots[play.slot].HasUnit) ShowMessage("Sacrifice de « " + playerSlots[play.slot].Unit.DisplayName + " » pour faire de la place.");
            }

            int enemies = CountUnits(engine.Bot), allies = CountUnits(engine.Player);
            switch (def.Targeting)
            {
                case TargetRule.SingleEnemyUnit: play.enemySide = true; play.min = play.max = 1; break;
                case TargetRule.TwoDistinctEnemyUnits: play.enemySide = true; play.min = play.max = 2; break;
                case TargetRule.OneOrTwoDistinctEnemyUnits: play.enemySide = true; play.min = 1; play.max = 2; break;
                case TargetRule.SingleAlliedUnit:
                case TargetRule.SingleAlliedUnitWithoutEquipment:
                case TargetRule.SingleAlliedUnitWithoutEsquive: play.enemySide = false; play.min = play.max = 1; break;
                case TargetRule.UnitArrivalOptionalEnemy: play.enemySide = true; play.min = 0; play.max = 1; break;
                case TargetRule.UnitArrivalOptionalOtherAlly: play.enemySide = false; play.min = 0; play.max = 1; break;
                case TargetRule.UnitArrivalOptionalTwoEnemies: play.enemySide = true; play.min = 0; play.max = 2; break;
                case TargetRule.UnitArrivalInfogeekChoice: play.enemySide = true; play.min = 0; play.max = 1; play.infogeek = true; break;
            }
            play.max = Mathf.Min(play.max, play.enemySide ? enemies : allies);

            if (play.max <= 0) { ExecutePlay(play); return; }

            targeting = play;
            v.Leaving = true;                        // la carte quitte l'éventail et attend sa cible
            v.Motion.targetPos = new Vector2(0f, -170f);
            v.Motion.targetScale = 0.85f;
            v.Motion.targetRot = 0f;
            HighlightTargets();
            ShowMessage(play.infogeek
                ? "Choisissez une unité ennemie à blesser, ou clic droit pour piocher."
                : (play.min == 0 ? "Choisissez une cible (clic droit : sans cible)." : "Choisissez " + (play.max > 1 ? "vos cibles" : "une cible") + " (clic droit : annuler)."), 30f);
        }

        static int SlotUnder(UnitView[] row, Vector2 p)
        {
            for (int i = 0; i < row.Length; i++)
                if (Mathf.Abs(p.x - row[i].Home.x) < UnitView.Width / 2f + 20f && Mathf.Abs(p.y - row[i].Home.y) < UnitView.Height / 2f + 60f)
                    return i;
            return -1;
        }

        static int CountUnits(PlayerState s)
        {
            int n = 0;
            foreach (var u in s.AliveUnits()) n++;
            return n;
        }

        void ExecutePlay(PendingPlay play)
        {
            targeting = null;
            ClearHighlights();
            var v = play.view;
            int idx = engine.Player.Hand.FindIndex(c => c.InstanceUid == v.Card.InstanceUid);
            var act = new GameAction
            {
                Kind = ActionKind.PlayCard,
                Actor = CampId.Player,
                HandIndex = idx,
                SlotIndex = play.slot,
                TargetSlot1 = play.picks.Count > 0 ? play.picks[0] : -1,
                TargetSlot2 = play.picks.Count > 1 ? play.picks[1] : -1,
                ChoiceBranch = play.infogeek && play.picks.Count > 0 ? 1 : 0
            };

            string reason = null;
            if (idx < 0 || !engine.CanExecuteAction(act, out reason))
            {
                v.Leaving = false;
                Refuse(v, idx < 0 ? "Carte introuvable." : reason);
                return;
            }

            // la carte part vers sa case (unité) ou vers le centre (sort), puis disparaît
            v.Leaving = true;
            hand.Remove(v.Card.InstanceUid);
            handOrder.Remove(v);
            if (hovered == v) { hovered = null; HidePreview(); }
            v.SetInteractable(false);
            StartCoroutine(FlyAway(v, play.slot >= 0 ? playerSlots[play.slot].Home : CenterPos));

            Execute(act);
        }

        IEnumerator FlyAway(CardView v, Vector2 to)
        {
            v.Motion.targetPos = to;
            v.Motion.targetScale = 0.7f;
            v.Motion.targetRot = 0f;
            float t = 0f;
            while (t < 0.3f) { t += Time.deltaTime; v.SetAlpha(1f - t / 0.3f); yield return null; }
            Destroy(v.gameObject);
        }

        void Refuse(CardView v, string reason)
        {
            AudioManager.Play("Refuse");
            ShowMessage(reason);
            if (v != null) v.Motion.Shake(10f, 0.3f);
        }

        public void OnSlotClicked(UnitView slot)
        {
            if (targeting != null)
            {
                bool rightSide = (slot.Camp == CampId.Bot) == targeting.enemySide;
                if (!rightSide || !slot.HasUnit || targeting.picks.Contains(slot.Slot)) { AudioManager.Play("Refuse"); return; }
                targeting.picks.Add(slot.Slot);
                slot.Motion.Punch(0.12f);
                AudioManager.Play("Click");
                slot.SetHighlight(new Color(1f, 0.85f, 0.3f, 0.9f));
                if (targeting.picks.Count >= targeting.max) ExecutePlay(targeting);
                return;
            }

            if (!IsMyTurn()) return;

            if (slot.Camp == CampId.Player)
            {
                if (selectedAttacker == slot) { Deselect(); return; }
                if (!slot.HasUnit) return;
                string r;
                bool canHitSomething = engine.GetValidAttackTargetSlots(CampId.Player, slot.Slot).Count > 0
                                       || engine.CanAttackHeart(CampId.Player, slot.Slot, out r);
                if (!slot.Unit.CanDeclareAttack || !canHitSomething)
                {
                    slot.Motion.Shake(8f, 0.25f);
                    AudioManager.Play("Refuse");
                    ShowMessage(slot.Unit.Silenced ? "Cette unité est réduite au silence."
                              : slot.Unit.EffectiveAtk <= 0 ? "Cette unité n'a pas d'attaque."
                              : "Cette unité a déjà attaqué ce tour.");
                    return;
                }
                Deselect();
                selectedAttacker = slot;
                slot.Motion.targetPos = slot.Home + new Vector2(0f, 24f);
                slot.Motion.targetScale = 1.08f;
                AudioManager.Play("Click");
                HighlightTargets();
                ShowMessage("Choisissez la cible de l'attaque.");
            }
            else if (selectedAttacker != null && slot.HasUnit)
            {
                if (!engine.GetValidAttackTargetSlots(CampId.Player, selectedAttacker.Slot).Contains(slot.Slot))
                {
                    AudioManager.Play("Refuse");
                    ShowMessage(engine.Bot.HasAnyGarde() ? "Une unité avec GARDE vous bloque le passage." : "Cible impossible.");
                    return;
                }
                Attack(selectedAttacker.Slot, slot.Slot);
            }
        }

        public void OnHeartClicked(HeartView heart)
        {
            if (selectedAttacker == null || heart.Camp != CampId.Bot || !IsMyTurn()) return;
            string reason;
            if (!engine.CanAttackHeart(CampId.Player, selectedAttacker.Slot, out reason))
            {
                AudioManager.Play("Refuse");
                ShowMessage(reason);
                return;
            }
            Attack(selectedAttacker.Slot, -1);
        }

        void Attack(int attackerSlot, int targetSlot)
        {
            Deselect();
            Execute(new GameAction { Kind = ActionKind.Attack, Actor = CampId.Player, SlotIndex = attackerSlot, TargetSlot1 = targetSlot });
        }

        public void OnRightClick()
        {
            if (targeting != null)
            {
                if (targeting.picks.Count >= targeting.min) { ExecutePlay(targeting); return; }
                targeting.view.Leaving = false;
                targeting = null;
                ClearHighlights();
                ShowMessage("Carte reprise en main.");
                RefreshPlayable();
                return;
            }
            Deselect();
        }

        public void OnBackgroundClicked()
        {
            if (targeting == null) Deselect();
        }

        void Deselect()
        {
            if (selectedAttacker != null)
            {
                selectedAttacker.Motion.targetPos = selectedAttacker.Home;
                selectedAttacker.Motion.targetScale = 1f;
            }
            selectedAttacker = null;
            ClearHighlights();
        }

        void HighlightTargets()
        {
            ClearHighlights();
            var red = new Color(1f, 0.3f, 0.2f, 0.75f);
            if (targeting != null)
            {
                var row = targeting.enemySide ? botSlots : playerSlots;
                foreach (var s in row) if (s.HasUnit) s.SetHighlight(targeting.enemySide ? red : new Color(0.4f, 1f, 0.5f, 0.75f));
                return;
            }
            if (selectedAttacker == null) return;
            foreach (int i in engine.GetValidAttackTargetSlots(CampId.Player, selectedAttacker.Slot)) botSlots[i].SetHighlight(red);
            string r;
            if (engine.CanAttackHeart(CampId.Player, selectedAttacker.Slot, out r)) botHeart.SetHighlight(red);
        }

        void ClearHighlights()
        {
            var none = new Color(1f, 1f, 1f, 0f);
            foreach (var s in playerSlots) s.SetHighlight(none);
            foreach (var s in botSlots) s.SetHighlight(none);
            botHeart.SetHighlight(none);
            playerHeart.SetHighlight(none);
        }

        void OnEndTurnClicked()
        {
            if (!IsMyTurn() || targeting != null) return;
            Deselect();
            AudioManager.Play("Click");
            endTurnImage.GetComponent<RectTransform>().localScale = Vector3.one * 0.92f;
            Execute(GameAction.MakeEndTurn(CampId.Player));
        }

        void Execute(GameAction act)
        {
            string err;
            pending.Clear();
            if (!engine.ExecuteAction(act, out err))
            {
                Refuse(null, err);
                RefreshAll();
                return;
            }
            StartCoroutine(PresentThenContinue());
        }

        // ------------------------------------------------------------------ tour de l'adversaire

        IEnumerator PresentThenContinue()
        {
            busy = true;
            RefreshPlayable();
            yield return PresentPending();
            endTurnImage.GetComponent<RectTransform>().localScale = Vector3.one;

            int guard = 0;
            while (!engine.IsGameOver && guard++ < 60)
            {
                if (engine.PendingScryCamp.HasValue && engine.PendingScryCamp.Value == CampId.Player)
                {
                    // première version : on garde l'ordre de la pioche
                    string err;
                    pending.Clear();
                    engine.ExecuteAction(new GameAction { Kind = ActionKind.ResolveScryTop2, Actor = CampId.Player, ChoiceBranch = 0 }, out err);
                    yield return PresentPending();
                    continue;
                }
                if (engine.ActiveCamp != CampId.Bot) break;

                yield return new WaitForSeconds(botStepDelay);
                pending.Clear();
                var step = BotAI.ExecuteNextStep(engine);
                if (step == null)
                {
                    string err;
                    engine.ExecuteAction(GameAction.MakeEndTurn(CampId.Bot), out err);
                }
                else if (!string.IsNullOrEmpty(step.Summary)) ShowMessage(step.Summary);
                yield return PresentPending();
            }

            busy = false;
            RefreshAll();
            if (engine.IsGameOver) ShowGameOver();
        }

        // carte en cours de résolution, pour donner aux cibles l'effet propre à cette carte
        CardDef ctxCard;
        CampId ctxActor;
        bool ctxHasCastFx;
        readonly HashSet<int> ctxTargets = new HashSet<int>();

        IEnumerator PresentPending()
        {
            var events = new List<GameEvent>(pending);
            pending.Clear();
            ctxCard = null;
            ctxHasCastFx = false;
            ctxTargets.Clear();
            foreach (var e in events)
            {
                if (ctxCard != null && IsTargetEvent(e.Type) && e.TargetSlot >= 0 && ctxTargets.Add((int)e.TargetCamp * 10 + e.TargetSlot))
                {
                    float wait = cardFx.Target(ctxCard, e, ctxActor);
                    if (wait > 0f) yield return Wait(wait);
                }
                yield return PlayEvent(e);
            }
            RefreshAll();
        }

        static bool IsTargetEvent(GameEventType t)
        {
            switch (t)
            {
                case GameEventType.SpellCast:
                case GameEventType.UnitSilenced:
                case GameEventType.UnitEntraved:
                case GameEventType.UnitDissipated:
                case GameEventType.UnitPoisoned:
                case GameEventType.UnitBuffed:
                case GameEventType.EquipmentAttached:
                case GameEventType.DirectDamage:
                case GameEventType.AttackResolved:
                    return true;
                default:
                    return false;
            }
        }

        // ---- IBoardPositions : où sont les choses, pour CardFx
        public Vector2 HeartPos(CampId camp) { return HeartOf(camp).Home; }
        public Vector2 SlotPos(CampId camp, int slot) { var v = ViewAt(camp, slot); return v != null ? v.Home : HeartPos(camp); }
        public float RowY(CampId camp) { return camp == CampId.Player ? PlayerRowY : BotRowY; }

        // ------------------------------------------------------------------ mise en scène des événements

        IEnumerator PlayEvent(GameEvent e)
        {
            switch (e.Type)
            {
                case GameEventType.TurnStarted:
                    RefreshAll();
                    Banner(e.Actor == CampId.Player ? "VOTRE TOUR" : "TOUR ADVERSE");
                    AudioManager.Play(e.Actor == CampId.Player ? "TurnStart" : "EnemyTurn");
                    yield return Wait(0.45f);
                    break;

                case GameEventType.CardDrawn:
                    if (e.Actor == CampId.Player) RefreshHand(1); else RefreshBotHand();
                    deckText.text = engine.Player.DrawPile.Count + " cartes";
                    yield return Wait(0.12f);
                    break;

                case GameEventType.CardPlayed:
                    if (e.Card != null && e.Card.IsSpecial && e.Card.OwnerChampion.HasValue)
                        AudioManager.Play("Sig" + e.Card.OwnerChampion.Value);
                    if (e.Actor == CampId.Bot && e.Card != null) yield return ShowcaseBotCard(e.Card);
                    ctxCard = e.Card;
                    ctxActor = e.Actor;
                    if (e.Card != null && e.Card.PlayKind != CardPlayKind.Unit)
                    {
                        float castWait = cardFx.Cast(e.Card, e.Actor);
                        ctxHasCastFx = castWait > 0f;
                        if (ctxHasCastFx) yield return Wait(castWait);
                    }
                    break;

                case GameEventType.UnitSummoned:
                {
                    var v = ViewAt(e.Actor, e.SourceSlot >= 0 ? e.SourceSlot : e.TargetSlot);
                    if (v != null)
                    {
                        v.SetUnit(engine.GetState(e.Actor).Slots[v.Slot]);
                        v.Motion.Teleport(v.Home + new Vector2(0f, 60f), 1.45f);
                        v.Motion.targetPos = v.Home; v.Motion.targetScale = 1f;
                        yield return Wait(0.12f);
                        AudioManager.Play("Place", 1.1f);
                        worldMotion.Shake(7f, 0.2f);
                        Burst(v.Home, new Color(0.9f, 0.8f, 0.6f), 14, 380f);
                        float summonWait = cardFx.Summon(e.Card, e.Actor, v.Slot);
                        if (summonWait > 0f) yield return Wait(summonWait);
                    }
                    yield return Wait(0.25f);
                    break;
                }

                case GameEventType.AttackResolved:
                    yield return PlayAttack(e);
                    break;

                case GameEventType.DirectDamage:
                case GameEventType.ReflectedDamage:
                {
                    Vector2 at = TargetPos(e);
                    Hit(e, at, e.Value);
                    AudioManager.Play(e.Type == GameEventType.ReflectedDamage ? "Reflect" : "ElectricArc");
                    yield return Wait(0.3f);
                    break;
                }

                case GameEventType.HeartHealed:
                {
                    var h = HeartOf(e.TargetCamp);
                    h.Motion.Punch(0.18f);
                    FloatText(h.Home + new Vector2(0f, 40f), "+" + e.Value, new Color(0.5f, 1f, 0.55f));
                    Burst(h.Home, new Color(0.5f, 1f, 0.6f), 12, 200f);
                    AudioManager.Play("Heal");
                    if (e.TargetHpAfter >= 0) h.SetHp(e.TargetHpAfter, e.TargetMaxHp > 0 ? e.TargetMaxHp : 35);
                    yield return Wait(0.3f);
                    break;
                }

                case GameEventType.EgoTriggered:
                    // Ego absorbe le malus : le dôme doré vole en éclats
                    fx.Dome(HeartOf(e.Actor).Home, new Color(1f, 0.82f, 0.35f), 300f, true, 0.8f);
                    AudioManager.Play("AuraBreak");
                    Float(e);
                    yield return Wait(0.6f);
                    break;

                case GameEventType.AuraActivated:
                    AudioManager.Play("AuraBreak");
                    Burst(HeartOf(e.Actor).Home, new Color(1f, 0.85f, 0.3f), 24, 450f);
                    Float(e);
                    yield return Wait(0.45f);
                    break;

                case GameEventType.SpellCast:
                {
                    bool malus = e.Card != null && e.Card.Family == CardFamily.Malus;
                    if (!ctxHasCastFx) AudioManager.Play(malus ? "SmokeSwirl" : "Buff");
                    if (!ctxHasCastFx) Burst(CenterPos, malus ? new Color(0.6f, 0.3f, 0.9f) : new Color(1f, 0.85f, 0.4f), 22, 420f);
                    Float(e);
                    yield return Wait(0.35f);
                    break;
                }

                case GameEventType.UnitSilenced:
                case GameEventType.UnitEntraved:
                    AudioManager.Play("Silence");
                    Punch(e, 0.1f); Float(e);
                    yield return Wait(0.3f);
                    break;

                case GameEventType.UnitPoisoned:
                    AudioManager.Play("Poison");
                    Punch(e, 0.08f); Float(e);
                    yield return Wait(0.3f);
                    break;

                case GameEventType.UnitBuffed:
                case GameEventType.EquipmentAttached:
                    AudioManager.Play(e.Type == GameEventType.UnitBuffed ? "Upgrade" : "Buff");
                    Punch(e, 0.18f); Float(e);
                    yield return Wait(0.3f);
                    break;

                case GameEventType.UnitDissipated:
                    AudioManager.Play("Dispel");
                    Punch(e, 0.1f); Float(e);
                    yield return Wait(0.3f);
                    break;

                case GameEventType.EsquiveConsumed:
                    AudioManager.Play("Dodge");
                    Float(e);
                    yield return Wait(0.3f);
                    break;

                case GameEventType.UnitSacrificed:
                    AudioManager.Play("KO");
                    yield return Wait(0.2f);
                    break;

                case GameEventType.FissureTriggered:
                    AudioManager.Play("Fissure", 1.2f);
                    worldMotion.Shake(22f, 0.6f);
                    Float(e);
                    yield return Wait(0.6f);
                    break;

                case GameEventType.GameEnded:
                    break;

                default:
                    Float(e);
                    break;
            }
        }

        IEnumerator PlayAttack(GameEvent e)
        {
            var attacker = ViewAt(e.Actor, e.SourceSlot);
            Vector2 target = TargetPos(e);
            if (attacker != null)
            {
                // élan vers la cible
                attacker.transform.SetAsLastSibling();
                attacker.Motion.posSharpness = 24f;
                attacker.Motion.targetPos = Vector2.Lerp(attacker.Home, target, 0.6f);
                attacker.Motion.targetScale = 1.12f;
                yield return Wait(0.13f);
            }

            bool heavy = e.Value >= 5 || e.TargetSlot < 0;
            AudioManager.Play(heavy ? "AttackHeavy" : "AttackLight", 1f + Mathf.Min(e.Value, 8) * 0.04f);
            AudioManager.Play(e.BlockedValue > 0 ? "ImpactGuard" : "ImpactBody");
            if (e.DodgedByEsquive) AudioManager.Play("Dodge");
            Hit(e, target, e.Value);
            yield return HitStop(0.05f + Mathf.Min(e.Value, 8) * 0.008f);

            if (attacker != null)
            {
                attacker.Motion.targetPos = attacker.Home;
                attacker.Motion.targetScale = 1f;
                attacker.Motion.posSharpness = 14f;
            }

            if (e.TargetDestroyed && e.TargetSlot >= 0)
            {
                var victim = ViewAt(e.TargetCamp, e.TargetSlot);
                if (victim != null)
                {
                    yield return Wait(0.15f);
                    AudioManager.Play("KO");
                    Burst(victim.Home, new Color(0.7f, 0.7f, 0.7f), 26, 520f);
                    victim.Motion.targetScale = 0.6f;
                    yield return Wait(0.18f);
                    victim.FadeOut();
                    victim.Motion.Teleport(victim.Home);
                }
            }
            yield return Wait(0.25f);
        }

        void Hit(GameEvent e, Vector2 at, int damage)
        {
            string txt = e.DodgedByEsquive ? "ESQUIVE" : "-" + damage + (e.BlockedValue > 0 ? "  (" + e.BlockedValue + " bloqués)" : "");
            FloatText(at + new Vector2(0f, 50f), txt, new Color(1f, 0.35f, 0.3f), damage >= 5 ? 64 : 48);
            Burst(at, new Color(1f, 0.55f, 0.25f), 10 + damage * 3, 300f + damage * 40f);
            worldMotion.Shake(4f + damage * 1.6f, 0.25f);

            if (e.TargetSlot < 0)
            {
                var h = HeartOf(e.TargetCamp);
                h.Motion.Shake(10f + damage * 2f, 0.35f);
                if (e.TargetHpAfter >= 0) h.SetHp(e.TargetHpAfter, e.TargetMaxHp > 0 ? e.TargetMaxHp : 35);
            }
            else
            {
                var v = ViewAt(e.TargetCamp, e.TargetSlot);
                if (v == null) return;
                v.Motion.Shake(10f + damage * 2f, 0.3f);
                v.Flash(new Color(1f, 0.15f, 0.1f, 0.7f));
                if (e.TargetHpAfter >= 0) v.SetHp(e.TargetHpAfter, e.TargetMaxHp);
            }
        }

        IEnumerator ShowcaseBotCard(CardDef card)
        {
            var img = Ui.Image("Carte adverse", fxLayer, new Vector2(CardView.Width, CardView.Height), BotHandPos, Color.white, Ui.CardRecto(card.Id));
            img.preserveAspect = true;
            var m = img.gameObject.AddComponent<Motion>();
            m.Teleport(BotHandPos, 0.5f, 180f);
            m.targetPos = CenterPos;
            m.targetScale = 1.6f;
            m.targetRot = 0f;
            AudioManager.Play("Place");
            yield return Wait(0.95f);
            var group = img.gameObject.AddComponent<CanvasGroup>();
            m.targetScale = 1.8f;
            for (float t = 0f; t < 0.2f; t += Time.deltaTime) { group.alpha = 1f - t / 0.2f; yield return null; }
            Destroy(img.gameObject);
        }

        // ------------------------------------------------------------------ petits effets

        UnitView ViewAt(CampId camp, int slot)
        {
            if (slot < 0 || slot > 4) return null;
            return camp == CampId.Player ? playerSlots[slot] : botSlots[slot];
        }

        HeartView HeartOf(CampId camp) { return camp == CampId.Player ? playerHeart : botHeart; }

        Vector2 TargetPos(GameEvent e)
        {
            var v = ViewAt(e.TargetCamp, e.TargetSlot);
            return v != null ? v.Home : HeartOf(e.TargetCamp).Home;
        }

        void Punch(GameEvent e, float amount)
        {
            var v = ViewAt(e.TargetCamp, e.TargetSlot);
            if (v != null) v.Motion.Punch(amount);
        }

        void Float(GameEvent e)
        {
            if (!string.IsNullOrEmpty(e.FloatingText)) FloatText(TargetPos(e) + new Vector2(0f, 60f), e.FloatingText, new Color(1f, 0.9f, 0.6f), 30);
        }

        void FloatText(Vector2 at, string text, Color color, int size = 48)
        {
            var t = Ui.Text("Texte flottant", fxLayer, new Vector2(700f, 90f), at, size, color);
            t.text = text;
            StartCoroutine(FloatRoutine(t, at));
        }

        IEnumerator FloatRoutine(Text t, Vector2 from)
        {
            var rt = t.rectTransform;
            Vector2 vel = new Vector2(Random.Range(-60f, 60f), 420f);
            Vector2 p = from;
            float life = 1.1f;
            for (float a = 0f; a < life; a += Time.deltaTime)
            {
                vel.y -= 900f * Time.deltaTime;                  // saute puis retombe
                p += vel * Time.deltaTime;
                rt.anchoredPosition = p;
                rt.localScale = Vector3.one * (a < 0.1f ? Mathf.Lerp(0.4f, 1.25f, a / 0.1f) : Mathf.Lerp(1.25f, 1f, (a - 0.1f) * 4f));
                var c = t.color; c.a = Mathf.Clamp01((life - a) / 0.35f); t.color = c;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        void Burst(Vector2 at, Color color, int count, float speed)
        {
            StartCoroutine(BurstRoutine(at, color, Mathf.Clamp(count, 4, 48), speed));
        }

        IEnumerator BurstRoutine(Vector2 at, Color color, int count, float speed)
        {
            var parts = new Image[count];
            var vels = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float size = Random.Range(10f, 26f);
                parts[i] = Ui.Image("Étincelle", fxLayer, new Vector2(size, size), at, color, Ui.SoftCircle);
                vels[i] = Random.insideUnitCircle.normalized * speed * Random.Range(0.35f, 1f);
            }
            const float life = 0.6f;
            for (float a = 0f; a < life; a += Time.deltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    vels[i] *= 1f - 3f * Time.deltaTime;
                    vels[i].y -= 500f * Time.deltaTime;
                    var rt = parts[i].rectTransform;
                    rt.anchoredPosition += vels[i] * Time.deltaTime;
                    var c = color; c.a = 1f - a / life; parts[i].color = c;
                }
                yield return null;
            }
            foreach (var p in parts) Destroy(p.gameObject);
        }

        IEnumerator HitStop(float duration)
        {
            Time.timeScale = 0.03f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
        }

        static IEnumerator Wait(float seconds) { yield return new WaitForSeconds(seconds); }

        void ShowMessage(string text, float duration = 2.4f)
        {
            if (string.IsNullOrEmpty(text)) return;
            messageText.text = text;
            messageTimer = duration;
        }

        void Banner(string text)
        {
            bannerText.text = text;
            bannerGroup.alpha = 1f;
            var m = bannerText.GetComponent<Motion>();
            m.Teleport(CenterPos, 0.6f);
            m.targetScale = 1f;
            m.Punch(0.2f);
        }

        void ShowGameOver()
        {
            bool win = engine.Winner.HasValue && engine.Winner.Value == CampId.Player;
            AudioManager.StopMusic();
            AudioManager.Play(win ? "Victory" : "Defeat");
            gameOverText.text = win ? "VICTOIRE" : "DÉFAITE";
            gameOverPanel.SetActive(true);
        }
    }
}
