using System.Collections;
using System.Collections.Generic;
using ArthurCoeurDePierre;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Menu principal : choix du champion, de l'adversaire et de la difficulté, puis lancement du duel.
    /// Les choix sont mémorisés d'une partie à l'autre.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        const string PrefChampion = "menu.champion", PrefOpponent = "menu.opponent", PrefDifficulty = "menu.difficulty";
        const int RandomOpponent = -1;

        BattleController battle;
        GameObject canvasGo;
        CanvasGroup group;
        Image background;
        Text descTitle, descText, talentText;
        readonly List<ChampionPanel> panels = new List<ChampionPanel>();
        readonly List<Toggle> opponentButtons = new List<Toggle>();
        readonly List<Toggle> difficultyButtons = new List<Toggle>();

        ChampionId champion;
        int opponent;               // -1 = aléatoire, sinon un ChampionId
        BotDifficulty difficulty;
        bool leaving;
        public bool Leaving { get { return leaving; } }

        sealed class Toggle
        {
            public Image image;
            public Text text;
            public int value;
        }

        // ------------------------------------------------------------------ cycle de vie

        void Start()
        {
            battle = FindAnyObjectByType<BattleController>();
            champion = (ChampionId)PlayerPrefs.GetInt(PrefChampion, (int)ChampionId.Arthur);
            opponent = PlayerPrefs.GetInt(PrefOpponent, RandomOpponent);
            difficulty = (BotDifficulty)PlayerPrefs.GetInt(PrefDifficulty, (int)BotDifficulty.Chevalier);
            Build();
            Show();
        }

        public void Show()
        {
            leaving = false;
            canvasGo.SetActive(true);
            group.alpha = 0f;
            group.blocksRaycasts = true;
            AudioManager.PlayMusicTrack("Home");
            Select(champion, false);
            RefreshToggles();
            StartCoroutine(Enter());
        }

        IEnumerator Enter()
        {
            // les panneaux arrivent du bas l'un après l'autre
            for (int i = 0; i < panels.Count; i++) panels[i].motion.Teleport(panels[i].home + new Vector2(0f, -500f), 0.8f, (i - 1.5f) * 6f);
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime) { group.alpha = t / 0.35f; yield return null; }
            group.alpha = 1f;
            for (int i = 0; i < panels.Count; i++)
            {
                panels[i].motion.targetPos = panels[i].home;
                panels[i].motion.targetScale = 1f;
                panels[i].motion.targetRot = 0f;
                yield return new WaitForSecondsRealtime(0.07f);
            }
        }

        public void Fight()
        {
            if (leaving) return;
            leaving = true;
            AudioManager.Play("EnterBoss");
            PlayerPrefs.SetInt(PrefChampion, (int)champion);
            PlayerPrefs.SetInt(PrefOpponent, opponent);
            PlayerPrefs.SetInt(PrefDifficulty, (int)difficulty);
            PlayerPrefs.Save();
            StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            group.blocksRaycasts = false;
            var chosen = panels.Find(p => p.id == champion);
            if (chosen != null) { chosen.motion.targetScale = 1.25f; chosen.motion.Punch(0.15f); }
            foreach (var p in panels) if (p != chosen) p.motion.targetPos = p.home + new Vector2(0f, -600f);
            yield return new WaitForSecondsRealtime(0.45f);
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime) { group.alpha = 1f - t / 0.35f; yield return null; }
            canvasGo.SetActive(false);

            ChampionId bot = opponent == RandomOpponent
                ? ChampionCatalog.CampaignCoreFour[Random.Range(0, ChampionCatalog.CampaignCoreFour.Length)]
                : (ChampionId)opponent;
            battle.BeginDuel(champion, bot, difficulty, Show);
        }

        // ------------------------------------------------------------------ choix

        public void Select(ChampionId id, bool withSound)
        {
            champion = id;
            var def = ChampionCatalog.Get(id);
            foreach (var p in panels)
            {
                bool on = p.id == id;
                p.selected = on;
                p.motion.targetScale = on ? 1.08f : 1f;
                if (on && withSound) p.motion.Punch(0.12f);
            }
            background.sprite = Ui.Load("Arena/table_" + def.Key);
            descTitle.text = def.Name.ToUpperInvariant() + "  ·  " + def.TerritoryName;
            descTitle.color = Accent(def);
            descText.text = def.ShortWinPlan;
            talentText.text = "Talent « " + def.TalentName + " » : " + def.TalentDesc;
            if (withSound) AudioManager.Play("Sig" + def.Name);
        }

        void RefreshToggles()
        {
            foreach (var t in opponentButtons) Paint(t, t.value == opponent);
            foreach (var t in difficultyButtons) Paint(t, t.value == (int)difficulty);
        }

        static void Paint(Toggle t, bool on)
        {
            t.image.color = on ? new Color(0.78f, 0.6f, 0.25f, 0.95f) : new Color(0.12f, 0.1f, 0.1f, 0.85f);
            t.text.color = on ? Color.white : new Color(0.8f, 0.75f, 0.68f);
        }

        public static Color Primary(ChampionDef d) { return new Color32(d.PrimaryR, d.PrimaryG, d.PrimaryB, 255); }
        public static Color Accent(ChampionDef d) { return new Color32(d.AccentR, d.AccentG, d.AccentB, 255); }

        // ------------------------------------------------------------------ construction

        void Build()
        {
            canvasGo = new GameObject("Menu principal", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            group = canvasGo.AddComponent<CanvasGroup>();
            var root = (RectTransform)canvasGo.transform;

            background = Ui.Image("Fond", root, Vector2.zero, Vector2.zero, new Color(0.45f, 0.42f, 0.42f), raycast: true);
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            Ui.Image("Voile haut", root, new Vector2(1920f, 260f), new Vector2(0f, 420f), new Color(0f, 0f, 0f, 0.45f));
            Ui.Image("Voile bas", root, new Vector2(1920f, 330f), new Vector2(0f, -375f), new Color(0f, 0f, 0f, 0.55f));

            var title = Ui.Text("Titre", root, new Vector2(1600f, 110f), new Vector2(0f, 445f), 86, new Color(1f, 0.86f, 0.5f));
            title.text = "LE CŒUR DE PIERRE";
            title.gameObject.AddComponent<Motion>().tiltFromVelocity = 0f;
            Ui.Text("Sous-titre", root, new Vector2(1600f, 50f), new Vector2(0f, 375f), 32, new Color(0.9f, 0.85f, 0.78f)).text = "Les Quatre Éclats  ·  Choisissez votre champion";

            var ids = ChampionCatalog.CampaignCoreFour;
            for (int i = 0; i < ids.Length; i++)
            {
                var p = ChampionPanel.Create(this, root, ChampionCatalog.Get(ids[i]), new Vector2((i - 1.5f) * 330f, 95f));
                panels.Add(p);
            }

            descTitle = Ui.Text("Champion choisi", root, new Vector2(1500f, 44f), new Vector2(0f, -232f), 34, Color.white);
            descText = Ui.Text("Plan de jeu", root, new Vector2(1500f, 40f), new Vector2(0f, -276f), 24, new Color(0.95f, 0.92f, 0.86f));
            talentText = Ui.Text("Talent", root, new Vector2(1500f, 60f), new Vector2(0f, -320f), 20, new Color(0.8f, 0.78f, 0.72f));

            Ui.Text("Libellé adversaire", root, new Vector2(240f, 40f), new Vector2(-720f, -395f), 24, new Color(1f, 0.86f, 0.5f), TextAnchor.MiddleRight).text = "Adversaire";
            var oppValues = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Aléatoire", RandomOpponent) };
            foreach (var id in ids) oppValues.Add(new KeyValuePair<string, int>(ChampionCatalog.Get(id).Name, (int)id));
            for (int i = 0; i < oppValues.Count; i++)
            {
                int v = oppValues[i].Value;
                opponentButtons.Add(MakeToggle(root, oppValues[i].Key, v, new Vector2(-520f + i * 175f, -395f), new Vector2(160f, 50f),
                    () => { opponent = v; AudioManager.Play("Click"); RefreshToggles(); }));
            }

            Ui.Text("Libellé difficulté", root, new Vector2(240f, 40f), new Vector2(-720f, -460f), 24, new Color(1f, 0.86f, 0.5f), TextAnchor.MiddleRight).text = "Difficulté";
            var diffs = new[] { new KeyValuePair<string, BotDifficulty>("Écuyer", BotDifficulty.Ecuyer),
                                new KeyValuePair<string, BotDifficulty>("Chevalier", BotDifficulty.Chevalier),
                                new KeyValuePair<string, BotDifficulty>("Seigneur", BotDifficulty.SeigneurNoir) };
            for (int i = 0; i < diffs.Length; i++)
            {
                var d = diffs[i].Value;
                difficultyButtons.Add(MakeToggle(root, diffs[i].Key, (int)d, new Vector2(-520f + i * 175f, -460f), new Vector2(160f, 50f),
                    () => { difficulty = d; AudioManager.Play("Click"); RefreshToggles(); }));
            }

            var fight = Ui.Image("Combattre", root, new Vector2(330f, 110f), new Vector2(690f, -430f), new Color(0.62f, 0.2f, 0.14f), raycast: true);
            fight.gameObject.AddComponent<Button>().onClick.AddListener(Fight);
            fight.gameObject.AddComponent<Motion>().tiltFromVelocity = 0f;
            fight.gameObject.AddComponent<HoverPunch>();
            Ui.Text("Texte", fight.transform, new Vector2(330f, 110f), Vector2.zero, 44, Color.white).text = "COMBATTRE";
        }

        Toggle MakeToggle(Transform parent, string label, int value, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var img = Ui.Image("Choix " + label, parent, size, pos, Color.black, raycast: true);
            img.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
            img.gameObject.AddComponent<Motion>().tiltFromVelocity = 0f;
            img.gameObject.AddComponent<HoverPunch>();
            var t = Ui.Text("Texte", img.transform, size, Vector2.zero, 22, Color.white);
            t.text = label;
            return new Toggle { image = img, text = t, value = value };
        }
    }
}
