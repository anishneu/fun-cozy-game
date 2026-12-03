using System;
using CozyGame.Core;
using CozyGame.MiniGames;
using UnityEngine;
using UnityEngine.UI;

namespace CozyGame.NinjaSamurai
{
    /// <summary>
    /// Covet the Crown's "choose your side" page (Start game in its menu): Ninja or Samurai, with
    /// each team's health, speed and four skills, and a Play as ... button.
    /// </summary>
    public static class SidePicker
    {
        public static void Open(GameMenu menu, Action<Team> pick)
        {
            var content = menu.ShowPage("Choose your side", "Friends you invited are split between the teams; bots fill the empty seats.", menu.ShowMain);
            var row = UiKit.HStack(content, "Sides", 40, 0, TextAnchor.UpperCenter);
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = false;
            row.GetComponent<RectTransform>().Place(new Vector2(0.5f, 1f), new Vector2(1500, 600), new Vector2(0.5f, 1f));
            Side(row.transform, Team.Ninja, IconKind.Shuriken, "Steal the crown", "Fast and fragile. Crack the cage, snatch the crown, and get it out.", pick);
            Side(row.transform, Team.Samurai, IconKind.Sword, "Guard the crown", "Tough and heavy-hitting. Hold the line until the timer runs out.", pick);
        }

        static void Side(Transform parent, Team team, IconKind icon, string role, string blurb, Action<Team> pick)
        {
            var loadout = TeamLoadout.Load(team);
            var tc = loadout != null ? loadout.teamColor : (team == Team.Ninja ? HudKit.NinjaBlue : HudKit.SamuraiRed);
            var card = GameMenu.Card(parent, "Side " + team);
            card.Size(height: 600, flexWidth: 1);
            var stripe = UiKit.Picture(card.transform, SpriteKit.Rounded(4), tc, "Stripe");
            stripe.type = Image.Type.Sliced;
            stripe.preserveAspect = false;
            stripe.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, 8), new Vector2(0.5f, 1f));
            stripe.rectTransform.anchorMin = new Vector2(0f, 1f);
            stripe.rectTransform.anchorMax = new Vector2(1f, 1f);
            stripe.rectTransform.sizeDelta = new Vector2(-44, 8);
            stripe.rectTransform.anchoredPosition = new Vector2(0, -2);

            var col = UiKit.VStack(card.transform, "Col", 10, 30, TextAnchor.UpperLeft);
            col.GetComponent<RectTransform>().Stretch();
            col.childForceExpandWidth = true;

            var top = UiKit.HStack(col.transform, "Top", 16, 0, TextAnchor.MiddleLeft);
            top.childForceExpandWidth = false;
            top.Size(height: 76);
            var badge = UiKit.Picture(top.transform, SpriteKit.Circle, new Color(tc.r * 0.55f, tc.g * 0.55f, tc.b * 0.55f), "Badge");
            badge.Size(72, 72);
            var bi = UiKit.Icon(badge.transform, icon, 40, Color.white);
            bi.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(40, 40));
            var names = UiKit.VStack(top.transform, "Names", 0, 0, TextAnchor.MiddleLeft);
            names.Size(width: 420, height: 72);
            HudKit.Text(names.transform, team.ToString().ToUpperInvariant(), 42, TextAnchor.MiddleLeft, HudKit.Paper).Size(height: 46);
            HudKit.Text(names.transform, role.ToUpperInvariant(), 18, TextAnchor.MiddleLeft, tc, false).Size(height: 24);

            UiKit.Label(col.transform, blurb, 19, TextAnchor.UpperLeft, HudKit.PaperDim).Size(height: 50);
            if (loadout != null)
            {
                UiKit.Label(col.transform, $"Health {loadout.maxHp:0}   ·   Speed {loadout.moveSpeed:0.0}   ·   Back in {loadout.respawnSeconds:0}s", 18, TextAnchor.MiddleLeft, HudKit.Paper).Size(height: 28);
                for (int i = 0; i < loadout.skills.Count && i < 4; i++)
                {
                    var s = loadout.skills[i];
                    if (s == null) continue;
                    var sr = UiKit.HStack(col.transform, "Skill", 12, 0, TextAnchor.MiddleLeft);
                    sr.childForceExpandWidth = false;
                    sr.Size(height: 40);
                    HudKit.Key(sr.transform, (i + 1).ToString(), 16);
                    UiKit.Icon(sr.transform, s.Icon, 26, tc);
                    var n = UiKit.Label(sr.transform, s.displayName, 19, TextAnchor.MiddleLeft, HudKit.Paper);
                    n.fontStyle = FontStyle.Bold;
                    n.Size(width: 150, height: 32);
                    UiKit.Label(sr.transform, Short(s.description), 16, TextAnchor.MiddleLeft, HudKit.PaperDim).Size(width: 380, height: 32);
                }
            }
            UiKit.Spacer(col.transform);
            var t = team;
            HudKit.Button(col.transform, "Play as " + team, () => pick(t), true, icon, 26).Size(height: 70);
        }

        static string Short(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int dot = s.IndexOf(". ", StringComparison.Ordinal);
            s = dot > 0 ? s.Substring(0, dot + 1) : s;
            int paren = s.IndexOf(" (", StringComparison.Ordinal);
            if (paren > 0) s = s.Substring(0, paren) + ".";
            return s.Length > 52 ? s.Substring(0, 50).TrimEnd() + "…" : s;
        }
    }
}
