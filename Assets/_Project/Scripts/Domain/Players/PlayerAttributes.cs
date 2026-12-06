using System;
using System.Collections.Generic;

namespace CSManager.Domain.Players
{
    /// <summary>
    /// 13 core Counter-Strike gameplay attributes stored as floats (0..100) for smooth daily progression.
    /// </summary>
    public sealed class PlayerGameplayAttributes
    {
        public float Aim { get; set; }
        public float Reflexes { get; set; }
        public float Movement { get; set; }
        public float CrosshairPlacement { get; set; }
        public float GameSense { get; set; }
        public float Positioning { get; set; }
        public float UtilityUsage { get; set; }
        public float Clutch { get; set; }
        public float EntryFragging { get; set; }
        public float Trading { get; set; }
        public float Communication { get; set; }
        public float Consistency { get; set; }
        public float Adaptability { get; set; }

        public PlayerGameplayAttributes Clone()
        {
            return new PlayerGameplayAttributes
            {
                Aim = Aim,
                Reflexes = Reflexes,
                Movement = Movement,
                CrosshairPlacement = CrosshairPlacement,
                GameSense = GameSense,
                Positioning = Positioning,
                UtilityUsage = UtilityUsage,
                Clutch = Clutch,
                EntryFragging = EntryFragging,
                Trading = Trading,
                Communication = Communication,
                Consistency = Consistency,
                Adaptability = Adaptability
            };
        }
    }

    /// <summary>
    /// 8 psychological / mental attributes (0..100).
    /// </summary>
    public sealed class PlayerMentalAttributes
    {
        public float Confidence { get; set; }
        public float Discipline { get; set; }
        public float Leadership { get; set; }
        public float Ambition { get; set; }
        public float Teamwork { get; set; }
        public float StressResistance { get; set; }
        public float Motivation { get; set; }
        public float Temperament { get; set; }

        public PlayerMentalAttributes Clone()
        {
            return new PlayerMentalAttributes
            {
                Confidence = Confidence,
                Discipline = Discipline,
                Leadership = Leadership,
                Ambition = Ambition,
                Teamwork = Teamwork,
                StressResistance = StressResistance,
                Motivation = Motivation,
                Temperament = Temperament
            };
        }
    }

    /// <summary>
    /// Proficiency (0..100) for each of the 6 competitive CS roles.
    /// </summary>
    public sealed class PlayerRoleProficiencies
    {
        public float IGL { get; set; }
        public float AWPer { get; set; }
        public float EntryFragger { get; set; }
        public float Support { get; set; }
        public float Lurker { get; set; }
        public float Rifler { get; set; }

        public float Get(PlayerRole role)
        {
            switch (role)
            {
                case PlayerRole.IGL: return IGL;
                case PlayerRole.AWPer: return AWPer;
                case PlayerRole.EntryFragger: return EntryFragger;
                case PlayerRole.Support: return Support;
                case PlayerRole.Lurker: return Lurker;
                default: return Rifler;
            }
        }

        public void Set(PlayerRole role, float value)
        {
            float clamped = Math.Max(0f, Math.Min(100f, value));
            switch (role)
            {
                case PlayerRole.IGL: IGL = clamped; break;
                case PlayerRole.AWPer: AWPer = clamped; break;
                case PlayerRole.EntryFragger: EntryFragger = clamped; break;
                case PlayerRole.Support: Support = clamped; break;
                case PlayerRole.Lurker: Lurker = clamped; break;
                default: Rifler = clamped; break;
            }
        }

        public PlayerRole GetBestRole()
        {
            PlayerRole best = PlayerRole.Rifler;
            float bestVal = Rifler;
            foreach (PlayerRole role in (PlayerRole[])Enum.GetValues(typeof(PlayerRole)))
            {
                float val = Get(role);
                if (val > bestVal)
                {
                    bestVal = val;
                    best = role;
                }
            }

            return best;
        }

        public PlayerRoleProficiencies Clone()
        {
            return new PlayerRoleProficiencies
            {
                IGL = IGL,
                AWPer = AWPer,
                EntryFragger = EntryFragger,
                Support = Support,
                Lurker = Lurker,
                Rifler = Rifler
            };
        }
    }

    public static class PlayerRatingCalculator
    {
        public static float CalculateRoleRating(
            PlayerGameplayAttributes g,
            PlayerMentalAttributes m,
            PlayerRoleProficiencies prof,
            PlayerRole role)
        {
            if (g == null || m == null) return 0f;

            float skillScore;
            switch (role)
            {
                case PlayerRole.IGL:
                    skillScore =
                        g.GameSense * 0.22f +
                        g.Communication * 0.18f +
                        m.Leadership * 0.16f +
                        g.UtilityUsage * 0.12f +
                        g.Adaptability * 0.10f +
                        g.Positioning * 0.08f +
                        g.Aim * 0.07f +
                        m.StressResistance * 0.07f;
                    break;

                case PlayerRole.AWPer:
                    skillScore =
                        g.Reflexes * 0.22f +
                        g.Aim * 0.18f +
                        g.Positioning * 0.16f +
                        g.CrosshairPlacement * 0.14f +
                        g.Clutch * 0.10f +
                        g.Consistency * 0.10f +
                        m.StressResistance * 0.10f;
                    break;

                case PlayerRole.EntryFragger:
                    skillScore =
                        g.EntryFragging * 0.22f +
                        g.Aim * 0.20f +
                        g.Reflexes * 0.18f +
                        g.Movement * 0.14f +
                        g.CrosshairPlacement * 0.12f +
                        m.Confidence * 0.08f +
                        g.Trading * 0.06f;
                    break;

                case PlayerRole.Support:
                    skillScore =
                        g.UtilityUsage * 0.22f +
                        g.Trading * 0.18f +
                        g.Communication * 0.15f +
                        g.Positioning * 0.13f +
                        m.Teamwork * 0.12f +
                        g.GameSense * 0.10f +
                        g.Aim * 0.10f;
                    break;

                case PlayerRole.Lurker:
                    skillScore =
                        g.GameSense * 0.20f +
                        g.Positioning * 0.20f +
                        g.Clutch * 0.16f +
                        g.Aim * 0.14f +
                        g.CrosshairPlacement * 0.12f +
                        g.Adaptability * 0.10f +
                        m.Discipline * 0.08f;
                    break;

                default: // Rifler
                    skillScore =
                        g.Aim * 0.22f +
                        g.CrosshairPlacement * 0.18f +
                        g.Trading * 0.14f +
                        g.Positioning * 0.12f +
                        g.Consistency * 0.12f +
                        g.Reflexes * 0.11f +
                        g.GameSense * 0.11f;
                    break;
            }

            float roleFamiliarity = prof != null ? prof.Get(role) : 75f;
            float familiarityFactor = 0.80f + (roleFamiliarity / 100f) * 0.20f;
            return Math.Max(1f, Math.Min(99f, skillScore * familiarityFactor));
        }

        public static float CalculateOverallRating(Player player)
        {
            if (player == null) return 0f;
            return CalculateRoleRating(player.Gameplay, player.Mental, player.Roles, player.PrimaryRole);
        }

        public static List<string> ExtractTopStrengths(PlayerGameplayAttributes g, int count = 3)
        {
            var pairs = BuildGameplayStatList(g);
            pairs.Sort((a, b) => b.Value.CompareTo(a.Value));
            var result = new List<string>(count);
            for (int i = 0; i < Math.Min(count, pairs.Count); i++)
            {
                result.Add($"{pairs[i].Name} ({pairs[i].Value:F0})");
            }
            return result;
        }

        public static List<string> ExtractWeaknesses(PlayerGameplayAttributes g, int count = 2)
        {
            var pairs = BuildGameplayStatList(g);
            pairs.Sort((a, b) => a.Value.CompareTo(b.Value));
            var result = new List<string>(count);
            for (int i = 0; i < Math.Min(count, pairs.Count); i++)
            {
                result.Add($"{pairs[i].Name} ({pairs[i].Value:F0})");
            }
            return result;
        }

        private static List<(string Name, float Value)> BuildGameplayStatList(PlayerGameplayAttributes g)
        {
            return new List<(string, float)>
            {
                ("Aim", g.Aim),
                ("Reflexes", g.Reflexes),
                ("Movement", g.Movement),
                ("Crosshair", g.CrosshairPlacement),
                ("Game Sense", g.GameSense),
                ("Positioning", g.Positioning),
                ("Utility", g.UtilityUsage),
                ("Clutch", g.Clutch),
                ("Entry", g.EntryFragging),
                ("Trading", g.Trading),
                ("Comms", g.Communication),
                ("Consistency", g.Consistency),
                ("Adaptability", g.Adaptability)
            };
        }
    }
}
