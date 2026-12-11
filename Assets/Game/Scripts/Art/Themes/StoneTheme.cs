using ArthurCoeurDePierre;
using UnityEngine;

namespace CoeurDePierre.Presentation.Art
{
    /// <summary>
    /// Plateau par défaut, pour un champion qui n'a pas encore le sien : dallage de basalte
    /// teinté de ses couleurs du catalogue, filets à sa couleur, poussière et rayons de lune.
    /// </summary>
    public sealed class StoneTheme : BoardTheme
    {
        public StoneTheme(ChampionDef def)
        {
            Key = def.Key;
            Territory = def.TerritoryName;
            Primary = new Color32(def.PrimaryR, def.PrimaryG, def.PrimaryB, 255);
            Accent = new Color32(def.AccentR, def.AccentG, def.AccentB, 255);
            AllyGlow = Color.Lerp(Accent, Color.white, 0.2f);
            ButtonFill = Primary * 0.3f;
            ButtonFill.a = 1f;
        }

        protected override void PaintBackground()
        {
            Color tintDark = Color.Lerp(Kit.Basalt, Primary * 0.2f, 0.3f), tintLight = Color.Lerp(Kit.BasaltLight, Primary * 0.4f, 0.3f);
            Each((x, y, c) =>
            {
                float m, id;
                return Flagstone(x, y, tintDark, tintLight, Kit.Ink, 130f, out m, out id) * 0.9f;
            });
            Ring(Center.x, Center.y, 190f, 2.5f, Kit.WithAlpha(Primary, 0.5f), false, 0.9f);
            CarvedLanes(0.5f, Kit.WithAlpha(Primary, 0.8f), Kit.BasaltLight * 1.8f);
            Dais(BotHeart.x, BotHeart.y - 95f, 150f, Kit.BasaltLight, Kit.Basalt, Kit.WithAlpha(Primary, 0.8f));
            Dais(PlayerHeart.x, PlayerHeart.y - 95f, 150f, Kit.BasaltLight, Kit.Basalt, Kit.WithAlpha(Primary, 0.8f));
            Dais(Deck.x, Deck.y - 75f, 110f, Kit.BasaltLight, Kit.Basalt, Kit.WithAlpha(Primary, 0.6f));
            Glow(0f, 135f, 900f, Primary, 0.12f);
            Glow(600f, 560f, 700f, Kit.Moon, 0.12f);
            Vignette(0.85f);
        }

        protected override Color FramePixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0.5f) return Color.clear;
            if (WindowDist(u, v) < 0f) return new Color(0.02f, 0.02f, 0.02f, 1f);
            Color c = Color.Lerp(Kit.Basalt, Kit.BasaltLight, Paint.Fbm(u * 0.08f, v * 0.08f, 3, 2) * 0.8f + v / SlotH * 0.3f);
            c = Color.Lerp(c, Primary, Kit.Band(-od, 4f, 2f) + WindowRim(u, v, 2.5f));
            if (v > 30f && v < 56f && u > 10f && u < SlotW - 10f) c = Color.Lerp(c, Color.black, 0.5f);
            c.a = Mathf.Clamp01(0.5f - od);
            return c;
        }

        protected override Color EmptyPixel(float u, float v)
        {
            float od = OuterDist(u, v);
            if (od > 0.5f) return Color.clear;
            return Color.Lerp(new Color(0f, 0f, 0f, 0.25f), Kit.WithAlpha(Primary, 0.5f), Kit.Band(-od, 3f, 1.5f));
        }

        public override void Decorate(RectTransform back, RectTransform front)
        {
            Mist(back, new Vector2(0f, -300f), new Vector2(2000f, 500f), new Color(0.8f, 0.85f, 1f, 0.07f), new Vector2(0.006f, 0f));
            foreach (float x in new[] { -500f, 400f })
            {
                var b = Beam(front, "Rayon de lune", new Vector2(x, 560f), 1150f, 320f, Kit.WithAlpha(Kit.Moon, 0.07f), x > 0 ? -12f : 12f);
                var s = Sway.On(b); s.angle = 3f; s.angleSpeed = 0.2f; s.alphaMin = 0.5f; s.alphaMax = 1f; s.alphaSpeed = 0.4f;
            }
            Drift.Create(front, "Poussière", Ui.SoftCircle, 45, new Vector2(1920f, 1080f), new Vector2(5f, 8f),
                         new Vector2(2f, 6f), Color.Lerp(Primary, Color.white, 0.6f), Color.white, 0.4f);
        }
    }
}
