using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Common;
using CSManager.Domain.Players;
using CSManager.Domain.Timeline;

namespace CSManager.Simulation.Players
{
    public static class PlayerFactory
    {
        private static readonly Dictionary<EsportsRegion, string[]> FirstNamesByRegion = new Dictionary<EsportsRegion, string[]>
        {
            { EsportsRegion.Europe, new[] { "Lukas", "Mikkel", "Henrik", "Mathias", "Robin", "Emil", "Jonas", "Felix", "Oscar", "Hugo", "Jan", "Kacper" } },
            { EsportsRegion.CIS, new[] { "Dmitry", "Artem", "Ivan", "Nikita", "Maxim", "Sergey", "Andrey", "Kirill", "Vladislav", "Egor", "Danil", "Alexey" } },
            { EsportsRegion.NorthAmerica, new[] { "Tyler", "Jordan", "Ethan", "Liam", "Noah", "Dylan", "Caleb", "Ryan", "Austin", "Trevor", "Logan", "Cole" } },
            { EsportsRegion.SouthAmerica, new[] { "Lucas", "Rafael", "Bruno", "Gabriel", "Matheus", "Pedro", "Thiago", "Felipe", "Rodrigo", "Vitor", "Gustavo", "Kaio" } },
            { EsportsRegion.Asia, new[] { "Min-Jun", "Wei", "Kenji", "Bat-Erdene", "Jian", "Hao", "Tae-Hyun", "Ren", "Anand", "Zhe", "Kaito", "Sora" } },
            { EsportsRegion.Oceania, new[] { "Lachlan", "Liam", "Connor", "Cooper", "Declan", "Brodie", "Mitchell", "Hayden", "Callum", "Toby" } }
        };

        private static readonly Dictionary<EsportsRegion, string[]> LastNamesByRegion = new Dictionary<EsportsRegion, string[]>
        {
            { EsportsRegion.Europe, new[] { "Nielsen", "Lindqvist", "Mueller", "Dupont", "Kowalski", "Hansen", "Berg", "Schmidt", "Bakker", "Rousseau", "Salo", "Novak" } },
            { EsportsRegion.CIS, new[] { "Smirnov", "Kuznetsov", "Petrov", "Volkov", "Morozov", "Sokolov", "Kovalenko", "Bondar", "Voronov", "Orlov", "Fedorov", "Pavlov" } },
            { EsportsRegion.NorthAmerica, new[] { "Miller", "Carter", "Brooks", "Bennett", "Hayes", "Foster", "Reed", "Cooper", "Morgan", "Parker", "Hughes", "Ward" } },
            { EsportsRegion.SouthAmerica, new[] { "Silva", "Santos", "Oliveira", "Souza", "Pereira", "Costa", "Almeida", "Ferreira", "Ribeiro", "Carvalho" } },
            { EsportsRegion.Asia, new[] { "Kim", "Chen", "Tanaka", "Wang", "Park", "Liu", "Sato", "Zhang", "Bold", "Lee" } },
            { EsportsRegion.Oceania, new[] { "Smith", "Kelly", "Taylor", "Wilson", "Edwards", "Campbell", "Stewart", "Murphy", "Walker" } }
        };

        private static readonly string[] NickRoots =
        {
            "kaze", "vortex", "flint", "nyx", "recoil", "strife", "zenith", "frost", "blaze", "lynx",
            "cipher", "phantom", "kairo", "draco", "ryu", "sable", "mira", "spark", "axon", "vecto",
            "pulse", "zero", "talon", "krono", "nexus", "havoc", "shade", "orbit", "flick", "smoke"
        };

        public static Player CreateFromHistoricalTemplate(
            HistoricalPlayerTemplate template,
            GameDate currentDate,
            EraRuleset ruleset,
            IRandom rng)
        {
            GameDate birthDate = GameDate.Parse(template.BirthDateIso);
            int age = Math.Max(15, currentDate.CalculateAge(birthDate));

            // Scale current skill relative to peak based on age at campaign start
            float ageRatio;
            if (age <= 17) ageRatio = 0.78f;
            else if (age <= 19) ageRatio = 0.88f;
            else if (age <= 21) ageRatio = 0.94f;
            else if (age <= 27) ageRatio = 0.99f;
            else if (age <= 30) ageRatio = 0.94f;
            else ageRatio = 0.87f;

            float baseTarget = ClampStat(template.PeakRating * ageRatio);
            PlayerGameplayAttributes gameplay = BuildAttributesAroundRole(baseTarget, template.PrimaryRole, rng, variance: 5f);
            PlayerMentalAttributes mental = BuildMentalAttributes(baseTarget, template.PrimaryRole, rng, age);
            PlayerRoleProficiencies roles = BuildRoleProficiencies(template.PrimaryRole, template.SecondaryRole, rng);

            var player = new Player
            {
                Id = template.TemplateId,
                FirstName = template.FirstName,
                LastName = template.LastName,
                Nickname = template.Nickname,
                InspiredBy = template.InspiredBy,
                BirthDateIso = template.BirthDateIso,
                Nationality = template.Nationality,
                Region = template.Region,
                PortraitId = "portrait_" + template.TemplateId,
                DebutYear = template.DebutYear,
                Status = RosterStatus.FreeAgent,
                Potential = template.Potential,
                CurrentForm = rng.Range(48f, 68f),
                Fatigue = rng.Range(5f, 20f),
                Morale = rng.Range(60f, 82f),
                LongevityFactor = template.LongevityFactor,
                Popularity = (int)ClampStat(template.PeakRating * 8f, 100f, 950f),
                PrimaryRole = template.PrimaryRole,
                SecondaryRole = template.SecondaryRole,
                Gameplay = gameplay,
                Mental = mental,
                Roles = roles,
                PreferredMapIds = PickPreferredMaps(ruleset, rng)
            };

            player.MarketValue = CalculateMarketValue(player, currentDate, ruleset);
            SeedInitialCareerSummary(player, template, currentDate, rng);
            return player;
        }

        private static void SeedInitialCareerSummary(
            Player player,
            HistoricalPlayerTemplate template,
            GameDate currentDate,
            IRandom rng)
        {
            int proYears = Math.Max(0, currentDate.Year - template.DebutYear);
            if (proYears <= 0) return;

            int activeYears = Math.Min(proYears, 11);
            int mapsPerYear = template.PeakRating >= 88f ? rng.Range(115, 165) : (template.PeakRating >= 82f ? rng.Range(85, 130) : rng.Range(55, 100));
            int totalMaps = activeYears * mapsPerYear;
            int totalRounds = totalMaps * 23;

            float ratingTarget = Math.Max(0.86f, Math.Min(1.34f, 0.80f + (template.PeakRating - 72f) * 0.020f + rng.Range(-0.03f, 0.03f)));
            float kpr = Math.Max(0.54f, Math.Min(0.92f, 0.56f + (ratingTarget - 0.85f) * 0.62f));
            float dpr = Math.Max(0.55f, Math.Min(0.76f, 0.72f - (ratingTarget - 0.90f) * 0.24f));
            float apr = template.PrimaryRole == PlayerRole.Support || template.PrimaryRole == PlayerRole.IGL ? 0.16f : 0.12f;
            float adr = Math.Max(60f, Math.Min(98f, kpr * 102f + apr * 28f));
            float kast = Math.Max(64f, Math.Min(79f, 65f + (ratingTarget - 0.85f) * 28f));
            float hsRatio = template.PrimaryRole == PlayerRole.AWPer ? 0.31f : (template.PrimaryRole == PlayerRole.EntryFragger ? 0.54f : 0.48f);

            int kills = Math.Max(1, (int)Math.Round(totalRounds * kpr));
            int deaths = Math.Max(1, (int)Math.Round(totalRounds * dpr));
            int assists = Math.Max(0, (int)Math.Round(totalRounds * apr));

            player.CareerStats = new PlayerCareerStats
            {
                MapsPlayed = totalMaps,
                RoundsPlayed = totalRounds,
                Kills = kills,
                Deaths = deaths,
                Assists = assists,
                Headshots = (int)Math.Round(kills * hsRatio),
                TotalDamage = (int)Math.Round(totalRounds * adr),
                KastRounds = (int)Math.Round(totalRounds * (kast / 100f)),
                ClutchesWon = Math.Max(2, totalMaps / (template.PrimaryRole == PlayerRole.Lurker ? 5 : 8)),
                OpeningKills = (int)Math.Round(totalMaps * (template.PrimaryRole == PlayerRole.EntryFragger || template.PrimaryRole == PlayerRole.AWPer ? 3.8f : 2.1f)),
                OpeningDeaths = (int)Math.Round(totalMaps * (template.PrimaryRole == PlayerRole.EntryFragger ? 3.4f : 1.9f)),
                MultiKillRounds = Math.Max(5, totalMaps * 3),
                RatingSum = ratingTarget * totalMaps
            };

            // Seed notable pre-campaign HLTV Top 20 / MVP / Trophy recognition scaled by era & peak caliber
            if (template.PeakRating >= 90f && activeYears >= 2)
            {
                int awardsCount = Math.Min(4, activeYears / 2);
                for (int y = 0; y < awardsCount; y++)
                {
                    int awardYear = Math.Max(template.DebutYear + 1, currentDate.Year - 1 - y);
                    if (awardYear < 2013) continue;
                    int rank = template.PeakRating >= 94f ? rng.Range(1, 5) : (template.PeakRating >= 92f ? rng.Range(3, 12) : rng.Range(8, 20));
                    player.Awards.Add(new PlayerAwardEntry
                    {
                        Kind = PlayerAwardKind.HltvTop20,
                        Title = $"HLTV Top 20 #{rank} ({awardYear})",
                        Year = awardYear,
                        Placement = rank,
                        IsMajorOrPrestige = rank <= 5
                    });

                    if (template.PeakRating >= 91f && y < 2)
                    {
                        player.Awards.Add(new PlayerAwardEntry
                        {
                            Kind = PlayerAwardKind.MvpMedal,
                            Title = $"S-Tier MVP ({awardYear})",
                            Year = awardYear,
                            Placement = 1,
                            IsMajorOrPrestige = true
                        });
                    }
                }
            }
            else if (template.PeakRating >= 87f && activeYears >= 3 && currentDate.Year >= 2014)
            {
                int rank = rng.Range(11, 21);
                player.Awards.Add(new PlayerAwardEntry
                {
                    Kind = PlayerAwardKind.HltvTop20,
                    Title = $"HLTV Top 20 #{rank} ({currentDate.Year - 1})",
                    Year = currentDate.Year - 1,
                    Placement = rank,
                    IsMajorOrPrestige = false
                });
            }
        }

        public static Player CreateProceduralPlayer(
            string id,
            EsportsRegion region,
            float targetSkill,
            float potential,
            GameDate currentDate,
            EraRuleset ruleset,
            IRandom rng,
            PlayerRole primaryRole,
            int age)
        {
            int birthYear = currentDate.Year - age;
            int birthMonth = rng.Range(1, 13);
            int birthDay = rng.Range(1, 28);
            var birthDate = new GameDate(birthYear, birthMonth, birthDay);

            string[] firstPool = FirstNamesByRegion[region];
            string[] lastPool = LastNamesByRegion[region];
            string first = firstPool[rng.NextInt(firstPool.Length)];
            string last = lastPool[rng.NextInt(lastPool.Length)];

            string root = NickRoots[rng.NextInt(NickRoots.Length)];
            string nick = rng.Chance(0.45)
                ? char.ToUpperInvariant(root[0]) + root.Substring(1) + rng.Range(1, 99)
                : char.ToUpperInvariant(root[0]) + root.Substring(1);

            PlayerRole secondary = PickSecondaryRole(primaryRole, rng);
            PlayerGameplayAttributes gameplay = BuildAttributesAroundRole(targetSkill, primaryRole, rng, variance: 8f);
            PlayerMentalAttributes mental = BuildMentalAttributes(targetSkill, primaryRole, rng, age);
            PlayerRoleProficiencies roles = BuildRoleProficiencies(primaryRole, secondary, rng);

            var player = new Player
            {
                Id = id,
                FirstName = first,
                LastName = last,
                Nickname = nick,
                InspiredBy = "Procedural Talent",
                BirthDateIso = birthDate.ToIsoString(),
                Nationality = DefaultCountryForRegion(region),
                Region = region,
                PortraitId = "portrait_proc_" + rng.Range(1, 16),
                DebutYear = currentDate.Year,
                Status = RosterStatus.FreeAgent,
                Potential = ClampStat(Math.Max(targetSkill, potential)),
                CurrentForm = rng.Range(42f, 62f),
                Fatigue = rng.Range(5f, 25f),
                Morale = rng.Range(55f, 78f),
                LongevityFactor = rng.Range(0.75f, 1.25f),
                Popularity = (int)Math.Max(10f, targetSkill * rng.Range(1.2f, 4.5f)),
                PrimaryRole = primaryRole,
                SecondaryRole = secondary,
                Gameplay = gameplay,
                Mental = mental,
                Roles = roles,
                PreferredMapIds = PickPreferredMaps(ruleset, rng)
            };

            player.MarketValue = CalculateMarketValue(player, currentDate, ruleset);
            return player;
        }

        public static void AssignContract(
            Player player,
            string orgId,
            string teamId,
            RosterStatus status,
            GameDate currentDate,
            EraRuleset ruleset,
            IRandom rng)
        {
            player.OrganizationId = orgId;
            player.TeamId = teamId;
            player.Status = status;

            float rating = player.OverallRating;
            double baseMonthly2025 = Math.Pow(Math.Max(1.0, rating - 35.0), 2.15) * 4.5;
            double scaledSalary = Math.Max(350.0, RoundToNearest(baseMonthly2025 * ruleset.EconomyScaleMultiplier, 10.0));

            int contractYears = rng.Range(1, 4);
            player.Contract = new PlayerContract
            {
                MonthlySalary = scaledSalary,
                BuyoutClause = RoundToNearest(player.MarketValue * rng.Range(1.25f, 1.85f), 100.0),
                SignedDateIso = currentDate.ToIsoString(),
                ExpiryDateIso = currentDate.AddYears(contractYears).ToIsoString()
            };
        }

        public static double CalculateMarketValue(Player player, GameDate currentDate, EraRuleset ruleset)
        {
            int age = Math.Max(15, currentDate.CalculateAge(GameDate.Parse(player.BirthDateIso)));
            float rating = player.OverallRating;

            double baseVal2025 = Math.Pow(Math.Max(1.0, rating - 35.0), 2.55) * 14.0;
            double potentialBonus = Math.Max(0.0, player.Potential - rating) * (age <= 21 ? 4500.0 : 1200.0);
            double ageMultiplier = age <= 20 ? 1.28 : (age <= 25 ? 1.15 : (age <= 28 ? 0.95 : Math.Max(0.35, 1.0 - (age - 28) * 0.12)));
            double formMultiplier = 0.85 + (player.CurrentForm / 100.0) * 0.30;
            double popularityBonus = player.Popularity * 120.0;

            double raw = (baseVal2025 + potentialBonus + popularityBonus) * ageMultiplier * formMultiplier;
            double scaled = raw * ruleset.EconomyScaleMultiplier;
            return Math.Max(1000.0, RoundToNearest(scaled, 100.0));
        }

        private static double RoundToNearest(double value, double step)
        {
            return Math.Round(value / step) * step;
        }

        private static PlayerGameplayAttributes BuildAttributesAroundRole(float baseTarget, PlayerRole role, IRandom rng, float variance)
        {
            float Next(float offset = 0f) => ClampStat(baseTarget + offset + rng.Range(-variance, variance));

            var g = new PlayerGameplayAttributes
            {
                Aim = Next(),
                Reflexes = Next(),
                Movement = Next(),
                CrosshairPlacement = Next(),
                GameSense = Next(),
                Positioning = Next(),
                UtilityUsage = Next(),
                Clutch = Next(),
                EntryFragging = Next(-3f),
                Trading = Next(),
                Communication = Next(),
                Consistency = Next(),
                Adaptability = Next()
            };

            switch (role)
            {
                case PlayerRole.IGL:
                    g.GameSense = ClampStat(g.GameSense + 7f);
                    g.Communication = ClampStat(g.Communication + 8f);
                    g.UtilityUsage = ClampStat(g.UtilityUsage + 5f);
                    break;
                case PlayerRole.AWPer:
                    g.Reflexes = ClampStat(g.Reflexes + 7f);
                    g.Positioning = ClampStat(g.Positioning + 6f);
                    g.Aim = ClampStat(g.Aim + 4f);
                    break;
                case PlayerRole.EntryFragger:
                    g.EntryFragging = ClampStat(g.EntryFragging + 10f);
                    g.Aim = ClampStat(g.Aim + 5f);
                    g.Movement = ClampStat(g.Movement + 5f);
                    break;
                case PlayerRole.Support:
                    g.UtilityUsage = ClampStat(g.UtilityUsage + 8f);
                    g.Trading = ClampStat(g.Trading + 6f);
                    g.Communication = ClampStat(g.Communication + 5f);
                    break;
                case PlayerRole.Lurker:
                    g.Positioning = ClampStat(g.Positioning + 7f);
                    g.GameSense = ClampStat(g.GameSense + 6f);
                    g.Clutch = ClampStat(g.Clutch + 6f);
                    break;
                default: // Rifler
                    g.Aim = ClampStat(g.Aim + 5f);
                    g.CrosshairPlacement = ClampStat(g.CrosshairPlacement + 5f);
                    g.Trading = ClampStat(g.Trading + 4f);
                    break;
            }

            return g;
        }

        private static PlayerMentalAttributes BuildMentalAttributes(float baseTarget, PlayerRole role, IRandom rng, int age)
        {
            float expBonus = Math.Max(-5f, Math.Min(8f, (age - 20) * 1.1f));
            float Next(float offset = 0f) => ClampStat(baseTarget * 0.92f + offset + expBonus + rng.Range(-10f, 10f));

            return new PlayerMentalAttributes
            {
                Confidence = Next(2f),
                Discipline = Next(),
                Leadership = Next(role == PlayerRole.IGL ? 14f : -6f),
                Ambition = ClampStat(rng.Range(55f, 95f)),
                Teamwork = Next(role == PlayerRole.Support ? 8f : 0f),
                StressResistance = Next(),
                Motivation = ClampStat(rng.Range(60f, 92f)),
                Temperament = ClampStat(rng.Range(45f, 90f))
            };
        }

        private static PlayerRoleProficiencies BuildRoleProficiencies(PlayerRole primary, PlayerRole secondary, IRandom rng)
        {
            var roles = new PlayerRoleProficiencies
            {
                IGL = rng.Range(25f, 55f),
                AWPer = rng.Range(25f, 60f),
                EntryFragger = rng.Range(35f, 65f),
                Support = rng.Range(40f, 70f),
                Lurker = rng.Range(35f, 65f),
                Rifler = rng.Range(55f, 78f)
            };

            roles.Set(secondary, rng.Range(74f, 88f));
            roles.Set(primary, rng.Range(90f, 100f));
            return roles;
        }

        private static PlayerRole PickSecondaryRole(PlayerRole primary, IRandom rng)
        {
            if (primary != PlayerRole.Rifler && rng.Chance(0.60)) return PlayerRole.Rifler;
            PlayerRole[] all = (PlayerRole[])Enum.GetValues(typeof(PlayerRole));
            PlayerRole candidate = all[rng.NextInt(all.Length)];
            return candidate == primary ? PlayerRole.Support : candidate;
        }

        private static List<string> PickPreferredMaps(EraRuleset ruleset, IRandom rng)
        {
            var result = new List<string>();
            if (ruleset?.ActiveMapPool == null || ruleset.ActiveMapPool.Count == 0) return result;

            int count = Math.Min(3, ruleset.ActiveMapPool.Count);
            while (result.Count < count)
            {
                string map = ruleset.ActiveMapPool[rng.NextInt(ruleset.ActiveMapPool.Count)];
                if (!result.Contains(map)) result.Add(map);
            }
            return result;
        }

        private static string DefaultCountryForRegion(EsportsRegion region)
        {
            switch (region)
            {
                case EsportsRegion.Europe: return "SE";
                case EsportsRegion.CIS: return "RU";
                case EsportsRegion.NorthAmerica: return "US";
                case EsportsRegion.SouthAmerica: return "BR";
                case EsportsRegion.Asia: return "CN";
                case EsportsRegion.Oceania: return "AU";
                default: return "EU";
            }
        }

        public static float ClampStat(float val, float min = 20f, float max = 99f)
        {
            return Math.Max(min, Math.Min(max, val));
        }
    }
}
