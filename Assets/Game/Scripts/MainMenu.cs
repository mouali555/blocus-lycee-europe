using System.Collections;
using System.Collections.Generic;
using ArthurCoeurDePierre;
using CoeurDePierre.Presentation.Art;
using UnityEngine;
using UnityEngine.UI;

namespace CoeurDePierre.Presentation
{
    /// <summary>
    /// Menu principal : nuit, lune et cloître en ruine ; le Cœur de pierre fissuré veille derrière les quatre stèles
    /// des champions. Choix du champion, de l'adversaire et de la difficulté, puis lancement du duel.
    /// Les choix sont mémorisés d'une partie à l'autre.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        const string PrefChampion = "menu.champion", PrefOpponent = "menu.opponent", PrefDifficulty = "menu.difficulty";
        const int RandomOpponent = -1;
        const float PanelsY = 6f;

        BattleController battle;
        GameObject canvasGo;
        CanvasGroup group, infoGroup;
        RectTransform title, infoBlock;
        Image divider, curtain, flash, aura, emblem, emblemGlow;
        Text descTitle, descTerritory, descText, talentName, talentText, subtitle;
        FancyButton fightButton;
        readonly List<ChampionPanel> panels = new List<ChampionPanel>();
        readonly List<Toggle> opponentButtons = new List<Toggle>();
        readonly List<Toggle> difficultyButtons = new List<Toggle>();

        ChampionId champion;
        int opponent;               // -1 = aléatoire, sinon un ChampionId
        BotDifficulty difficulty;
        bool leaving;
        Color auraTarget;
        public bool Leaving { get { return leaving; } }

        sealed class Toggle
        {
            public FancyButton button;
            public int value;
        }

        static readonly Color ChipOff = new Color(0.1f, 0.1f, 0.13f);
        static readonly Color ChipOn = new Color(0.85f, 0.66f, 0.3f);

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
            group.alpha = 1f;
            group.blocksRaycasts = true;
            AudioManager.PlayMusicTrack("Home");
            Select(champion, false);
            RefreshToggles();
            StopAllCoroutines();
            StartCoroutine(Enter());
        }

        IEnumerator Enter()
        {
            curtain.color = Color.black;
            flash.color = Color.clear;
            infoGroup.alpha = 0f;
            title.anchoredPosition = new Vector2(0f, 470f);
            title.localScale = Vector3.one * 1.08f;
            var tg = title.GetComponent<CanvasGroup>(); tg.alpha = 0f;
            divider.rectTransform.sizeDelta = new Vector2(0f, 40f);
            subtitle.color = Kit.WithAlpha(subtitle.color, 0f);
            for (int i = 0; i < panels.Count; i++) panels[i].motion.Teleport(panels[i].home + new Vector2(0f, -560f), 0.85f, (i - 1.5f) * 7f);
            fightButton.transform.localScale = Vector3.zero;

            // le rideau noir se lève, le titre descend et se pose
            StartCoroutine(Tween.Run(0.9f, k => curtain.color = new Color(0f, 0f, 0f, 1f - Tween.EaseInOut(k))));
            StartCoroutine(Tween.Run(0.9f, k =>
            {
                float e = Tween.EaseOut(k);
                title.anchoredPosition = new Vector2(0f, Mathf.Lerp(470f, 432f, e));
                title.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, e);
                tg.alpha = e;
            }, 0.15f));
            StartCoroutine(Tween.Run(0.7f, k => divider.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(0f, 640f, Tween.EaseOut(k)), 40f), 0.55f));
            StartCoroutine(Tween.Run(0.6f, k => subtitle.color = Kit.WithAlpha(subtitle.color, k), 0.8f));

            yield return new WaitForSecondsRealtime(0.35f);
            for (int i = 0; i < panels.Count; i++)
            {
                panels[i].motion.targetPos = panels[i].home;
                panels[i].motion.targetScale = panels[i].selected ? 1.06f : 1f;
                panels[i].motion.targetRot = 0f;
                yield return new WaitForSecondsRealtime(0.08f);
            }
            StartCoroutine(Tween.Run(0.5f, k =>
            {
                infoGroup.alpha = k;
                infoBlock.anchoredPosition = new Vector2(0f, Mathf.Lerp(-60f, 0f, Tween.EaseOut(k)));
            }));
            yield return new WaitForSecondsRealtime(0.25f);
            // le bouton surgit avec un léger dépassement
            yield return Tween.Run(0.4f, k => fightButton.transform.localScale = Vector3.one * (Tween.EaseOut(k) + Mathf.Sin(k * Mathf.PI) * 0.22f));
        }

        void Update()
        {
            if (aura == null) return;
            // l'aura du champion choisi glisse derrière sa stèle et prend sa couleur
            var target = panels.Find(p => p.id == champion);
            if (target != null)
            {
                var pos = aura.rectTransform.anchoredPosition;
                aura.rectTransform.anchoredPosition = Vector2.Lerp(pos, target.home + new Vector2(0f, 40f), 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            }
            aura.color = Color.Lerp(aura.color, auraTarget, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
            float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.4f), 4f);
            emblemGlow.color = Color.Lerp(emblemGlow.color, Kit.WithAlpha(auraTarget, 0.1f + beat * 0.12f), 0.1f);
            emblem.rectTransform.localScale = Vector3.one * (1f + beat * 0.012f);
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
            StopAllCoroutines();
            StartCoroutine(Leave());
        }

        IEnumerator Leave()
        {
            group.blocksRaycasts = false;
            var chosen = panels.Find(p => p.id == champion);
            if (chosen != null) { chosen.motion.targetScale = 1.22f; chosen.motion.targetPos = chosen.home + new Vector2(0f, 30f); chosen.motion.Punch(0.15f); }
            foreach (var p in panels) if (p != chosen) { p.motion.targetPos = p.home + new Vector2(0f, -640f); p.motion.targetRot = Random.Range(-8f, 8f); }
            Color tint = auraTarget;
            StartCoroutine(Tween.Run(0.3f, k => infoGroup.alpha = 1f - k));
            StartCoroutine(Tween.Run(0.5f, k => flash.color = new Color(tint.r, tint.g, tint.b, Mathf.Sin(k * Mathf.PI) * 0.45f)));
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Tween.Run(0.4f, k => curtain.color = new Color(0f, 0f, 0f, Tween.EaseInOut(k)));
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
            var theme = BoardThemes.For(def);
            foreach (var p in panels)
            {
                bool on = p.id == id;
                p.selected = on;
                if (!leaving) p.motion.targetScale = on ? 1.06f : 1f;
                if (on && withSound) p.motion.Punch(0.12f);
            }
            auraTarget = Kit.WithAlpha(theme.Primary, 0.32f);
            descTitle.text = def.Name.ToUpperInvariant();
            descTitle.color = Primary(def);
            var g = descTitle.GetComponent<GradientText>();
            g.top = Color.Lerp(Primary(def), Color.white, 0.5f); g.bottom = Color.Lerp(Primary(def), Kit.GoldDeep, 0.5f);
            descTitle.SetVerticesDirty();
            descTerritory.text = Kit.Spaced(def.TerritoryName.ToUpperInvariant());
            descTerritory.color = Accent(def);
            descText.text = def.ShortWinPlan;
            talentName.text = "Talent  ·  " + def.TalentName;
            talentName.color = Color.Lerp(Accent(def), Color.white, 0.25f);
            talentText.text = def.TalentDesc;
            if (withSound) AudioManager.Play("Sig" + def.Name);
        }

        void RefreshToggles()
        {
            foreach (var t in opponentButtons) Paint(t, t.value == opponent);
            foreach (var t in difficultyButtons) Paint(t, t.value == (int)difficulty);
        }

        static void Paint(Toggle t, bool on)
        {
            t.button.SetFill(on ? ChipOn : ChipOff);
            t.button.label.color = on ? new Color(0.08f, 0.05f, 0.02f) : Kit.Parchment;
            t.button.glowIdle = on ? 0.3f : 0f;
            var sh = t.button.label.GetComponent<Shadow>();
            if (sh != null) sh.effectColor = on ? new Color(1f, 0.95f, 0.75f, 0.35f) : new Color(0f, 0f, 0f, 0.75f);
            if (sh != null) sh.effectDistance = on ? new Vector2(0f, -1f) : new Vector2(0f, -2f);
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
            canvasGo.AddComponent<FitReference>();
            canvasGo.AddComponent<GraphicRaycaster>();
            group = canvasGo.AddComponent<CanvasGroup>();
            var root = (RectTransform)canvasGo.transform;

            // ---- le décor : nuit, lune, cloître en ruine
            var background = Ui.Image("Fond", root, Vector2.zero, Vector2.zero, Color.white, MenuArt.Background(), raycast: true);
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.sizeDelta = new Vector2(60f, 34f);
            var bgSway = Sway.On(background); bgSway.offset = new Vector2(14f, 6f); bgSway.offsetSpeed = 0.05f;

            var back = Ui.Stretch("Décor arrière", root);
            var moon = Kit.Glow("Halo de lune", back, new Vector2(900f, 700f), new Vector2(0f, 470f), new Color(0.6f, 0.68f, 1f, 0.2f));
            var ms = Sway.On(moon); ms.alphaMin = 0.6f; ms.alphaMax = 1f; ms.alphaSpeed = 0.35f;
            float[] rayX = { -260f, 0f, 260f };
            for (int i = 0; i < 3; i++)
            {
                var ray = Ui.Image("Rayon de lune", back, new Vector2(340f, 1200f), new Vector2(rayX[i] * 0.3f, 520f), new Color(0.7f, 0.78f, 1f, 0.07f), Kit.Ray);
                ray.rectTransform.pivot = new Vector2(0.5f, 1f);
                ray.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -rayX[i] * 0.07f);
                var rs = Sway.On(ray); rs.angle = 4f; rs.angleSpeed = 0.18f; rs.alphaMin = 0.4f; rs.alphaMax = 1f; rs.alphaSpeed = 0.3f; rs.phase = i * 2f;
            }

            // ---- le Cœur de pierre fissuré, une fissure par champion
            var ids = ChampionCatalog.CampaignCoreFour;
            var cracks = new Color[ids.Length];
            for (int i = 0; i < ids.Length; i++) cracks[i] = BoardThemes.For(ids[i]).Primary;
            emblemGlow = Kit.Glow("Lueur du Cœur", back, new Vector2(1100f, 1000f), new Vector2(0f, 40f), new Color(1f, 0.8f, 0.5f, 0.1f));
            emblem = Ui.Image("Cœur de pierre", back, new Vector2(820f, 820f), new Vector2(0f, 60f), new Color(1f, 1f, 1f, 0.2f), Kit.HeartEmblem(cracks));
            aura = Kit.Glow("Aura du champion", back, new Vector2(700f, 900f), new Vector2(0f, 40f), Color.clear);

            var mist = Ui.Rect("Brume", back, new Vector2(2100f, 360f), new Vector2(0f, -220f)).gameObject.AddComponent<RawImage>();
            mist.texture = MistTex();
            mist.color = new Color(0.75f, 0.75f, 0.95f, 0.16f);
            mist.raycastTarget = false;
            mist.uvRect = new Rect(0f, 0f, 2.2f, 1f);
            mist.gameObject.AddComponent<UvScroll>().speed = new Vector2(0.008f, 0f);

            // ---- titre
            title = Ui.Rect("Titre", root, new Vector2(1600f, 200f), new Vector2(0f, 432f));
            title.gameObject.AddComponent<CanvasGroup>();
            Kit.Glow("Halo du titre", title, new Vector2(1300f, 260f), Vector2.zero, new Color(1f, 0.75f, 0.4f, 0.16f));
            var titleText = Kit.Text("Nom du jeu", title, new Vector2(1600f, 120f), new Vector2(0f, 10f), Kit.Face.Title, 92, Kit.Gold, TextAnchor.MiddleCenter, true);
            titleText.text = "LE CŒUR DE PIERRE";
            divider = Ui.Image("Filet", title, new Vector2(640f, 40f), new Vector2(0f, -58f), Color.white, Kit.Divider);
            subtitle = Kit.Text("Sous-titre", title, new Vector2(1200f, 40f), new Vector2(0f, -88f), Kit.Face.Heading, 22, new Color(0.86f, 0.82f, 0.74f));
            subtitle.text = Kit.Spaced("LES QUATRE ÉCLATS", 1);

            // ---- les stèles des champions
            for (int i = 0; i < ids.Length; i++)
            {
                var p = ChampionPanel.Create(this, root, ChampionCatalog.Get(ids[i]), new Vector2((i - 1.5f) * 330f, PanelsY));
                panels.Add(p);
            }

            // ---- bloc d'information (champion choisi) et options
            infoBlock = Ui.Rect("Informations", root, new Vector2(1920f, 1080f), Vector2.zero);
            infoGroup = infoBlock.gameObject.AddComponent<CanvasGroup>();

            var info = Kit.Panel("Fiche du champion", infoBlock, new Vector2(1080f, 246f), new Vector2(-330f, -378f), Color.white);
            descTitle = Kit.Text("Nom", info.transform, new Vector2(500f, 50f), new Vector2(-250f, 88f), Kit.Face.Title, 40, Kit.Gold, TextAnchor.MiddleLeft, true);
            descTerritory = Kit.Text("Territoire", info.transform, new Vector2(520f, 30f), new Vector2(240f, 88f), Kit.Face.Heading, 16, Kit.Muted, TextAnchor.MiddleRight);
            Ui.Image("Filet", info.transform, new Vector2(1000f, 26f), new Vector2(0f, 58f), new Color(1f, 1f, 1f, 0.7f), Kit.Divider);
            descText = Kit.Text("Plan de jeu", info.transform, new Vector2(1000f, 56f), new Vector2(0f, 22f), Kit.Face.Body, 23, Kit.Parchment, TextAnchor.UpperLeft);
            Ui.Image("Losange", info.transform, new Vector2(20f, 20f), new Vector2(-490f, -28f), Color.white, Kit.Diamond);
            talentName = Kit.Text("Talent", info.transform, new Vector2(960f, 30f), new Vector2(10f, -28f), Kit.Face.Heading, 20, Kit.Gold, TextAnchor.MiddleLeft);
            talentText = Kit.Text("Effet du talent", info.transform, new Vector2(970f, 70f), new Vector2(15f, -78f), Kit.Face.Body, 18, Kit.Muted, TextAnchor.UpperLeft);

            var options = Kit.Panel("Options", infoBlock, new Vector2(600f, 184f), new Vector2(590f, -318f), Color.white);
            Kit.Text("Libellé adversaire", options.transform, new Vector2(560f, 24f), new Vector2(0f, 70f), Kit.Face.Label, 15, Kit.Gold, TextAnchor.MiddleLeft).text = Kit.Spaced("ADVERSAIRE");
            var oppValues = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("Aléatoire", RandomOpponent) };
            foreach (var id in ids) oppValues.Add(new KeyValuePair<string, int>(ChampionCatalog.Get(id).Name, (int)id));
            for (int i = 0; i < oppValues.Count; i++)
            {
                int v = oppValues[i].Value;
                opponentButtons.Add(MakeToggle(options.transform, oppValues[i].Key, v, new Vector2(-224f + i * 112f, 34f), new Vector2(104f, 44f),
                    () => { opponent = v; AudioManager.Play("Click"); RefreshToggles(); }));
            }
            Kit.Text("Libellé difficulté", options.transform, new Vector2(560f, 24f), new Vector2(0f, -12f), Kit.Face.Label, 15, Kit.Gold, TextAnchor.MiddleLeft).text = Kit.Spaced("DIFFICULTÉ");
            var diffs = new[] { new KeyValuePair<string, BotDifficulty>("Écuyer", BotDifficulty.Ecuyer),
                                new KeyValuePair<string, BotDifficulty>("Chevalier", BotDifficulty.Chevalier),
                                new KeyValuePair<string, BotDifficulty>("Seigneur", BotDifficulty.SeigneurNoir) };
            for (int i = 0; i < diffs.Length; i++)
            {
                var d = diffs[i].Value;
                difficultyButtons.Add(MakeToggle(options.transform, diffs[i].Key, (int)d, new Vector2(-188f + i * 188f, -48f), new Vector2(176f, 44f),
                    () => { difficulty = d; AudioManager.Play("Click"); RefreshToggles(); }));
            }

            fightButton = FancyButton.Make("Combattre", infoBlock, new Vector2(440f, 80f), new Vector2(590f, -462f), new Color(0.6f, 0.11f, 0.07f),
                                           "COMBATTRE", Kit.Face.Title, 40, new Color(1f, 0.9f, 0.7f), new Color(1f, 0.45f, 0.2f), Fight, true);
            fightButton.glowIdle = 0.25f; fightButton.glowHover = 0.7f; fightButton.pulse = true; fightButton.hoverScale = 1.06f;

            // ---- premier plan : braises et poussière de lune, cadre d'or de l'écran
            var front = Ui.Stretch("Décor avant", root);
            var embers = Drift.Create(front, "Braises", Ui.SoftCircle, 34, new Vector2(1920f, 1080f), new Vector2(8f, 26f),
                                      new Vector2(2f, 6f), new Color(1f, 0.7f, 0.35f), new Color(1f, 0.9f, 0.6f), 0.6f);
            embers.twinkle = 2.5f; embers.wobble = 22f;
            Drift.Create(front, "Poussière de lune", Ui.SoftCircle, 30, new Vector2(1920f, 1080f), new Vector2(-4f, -6f),
                         new Vector2(2f, 4f), new Color(0.7f, 0.8f, 1f), Color.white, 0.35f);
            var vignette = Ui.Image("Vignettage", front, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.55f), Kit.Vignette);
            vignette.rectTransform.anchorMin = Vector2.zero; vignette.rectTransform.anchorMax = Vector2.one;
            var border = Kit.Sliced("Cadre de l'écran", front, Vector2.zero, Vector2.zero, Kit.FrameSprite, new Color(1f, 1f, 1f, 0.55f));
            border.rectTransform.anchorMin = Vector2.zero; border.rectTransform.anchorMax = Vector2.one;
            border.rectTransform.sizeDelta = new Vector2(-36f, -36f);

            flash = Ui.Image("Éclair de couleur", root, Vector2.zero, Vector2.zero, Color.clear);
            flash.rectTransform.anchorMin = Vector2.zero; flash.rectTransform.anchorMax = Vector2.one;
            curtain = Ui.Image("Rideau", root, Vector2.zero, Vector2.zero, Color.black);
            curtain.rectTransform.anchorMin = Vector2.zero; curtain.rectTransform.anchorMax = Vector2.one;
        }

        Toggle MakeToggle(Transform parent, string label, int value, Vector2 pos, Vector2 size, System.Action onClick)
        {
            var b = FancyButton.Make("Choix " + label, parent, size, pos, ChipOff, label, Kit.Face.Label, 17, Kit.Parchment, Kit.Gold, onClick);
            b.hoverScale = 1.07f;
            b.glowHover = 0.35f;
            return new Toggle { button = b, value = value };
        }

        static Texture2D MistTex()
        {
            return Kit.Cached("tex.menumist", () =>
            {
                const int w = 256, h = 64;
                var p = new Art.Paint(w, h, Color.clear);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float n = Art.Paint.Fbm(x / (float)w * 4f, y / (float)h * 1f, 4, 13, 4);
                        float band = Mathf.Sin(y / (float)(h - 1) * Mathf.PI);
                        p.Px[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((n - 0.38f) * 2.4f) * band);
                    }
                return p.ToTexture(true);
            });
        }
    }
}
