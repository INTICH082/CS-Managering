using System;
using System.Collections.Generic;
using CSManager.Core.Random;
using CSManager.Core.Time;
using CSManager.Domain.Organization;
using CSManager.Domain.Players;
using CSManager.Domain.Staff;
using CSManager.Domain.Transfers;
using CSManager.Domain.World;
using CSManager.Simulation.Players;
using CSManager.Simulation.Staff;

namespace CSManager.Simulation.Transfers
{
    public static class TransferService
    {
        public static float GetScoutingKnowledge(WorldState state, string orgId, Player player)
        {
            if (player == null) return 0f;
            if (string.Equals(player.OrganizationId, orgId, StringComparison.Ordinal)) return 100f;

            Organization org = state?.Organizations.Find(o => string.Equals(o.Id, orgId, StringComparison.Ordinal));
            if (org?.ScoutReports != null)
            {
                ScoutedPlayerReport rep = org.ScoutReports.Find(r => string.Equals(r.PlayerId, player.Id, StringComparison.Ordinal));
                if (rep != null) return rep.Progress;
            }

            // Well-known Tier1 / high-popularity stars are partially known publicly
            return player.Popularity >= 650 ? 65f : 25f;
        }

        public static bool StartScouting(WorldState state, string orgId, string playerId, GameDate currentDate, out string message)
        {
            Organization org = state?.Organizations.Find(o => string.Equals(o.Id, orgId, StringComparison.Ordinal));
            Player player = state?.Players.Find(p => string.Equals(p.Id, playerId, StringComparison.Ordinal));
            if (org == null || player == null)
            {
                message = "Игрок или организация не найдены.";
                return false;
            }

            if (org.ScoutReports == null) org.ScoutReports = new List<ScoutedPlayerReport>();
            ScoutedPlayerReport report = org.ScoutReports.Find(r => string.Equals(r.PlayerId, playerId, StringComparison.Ordinal));
            if (report == null)
            {
                report = new ScoutedPlayerReport
                {
                    PlayerId = playerId,
                    Progress = GetScoutingKnowledge(state, orgId, player),
                    IsActivelyScouting = true,
                    LastUpdatedDateIso = currentDate.ToIsoString()
                };
                org.ScoutReports.Add(report);
            }
            else
            {
                report.IsActivelyScouting = true;
                report.LastUpdatedDateIso = currentDate.ToIsoString();
            }

            message = $"Скаутинг запущен для {player.Nickname} (изучен на {report.Progress:F0}%).";
            return true;
        }

        public static void ProcessDailyTransfersAndScouting(WorldState state, GameDate currentDate)
        {
            if (state == null) return;

            // 1. Advance active scouting assignments
            for (int o = 0; o < state.Organizations.Count; o++)
            {
                Organization org = state.Organizations[o];
                if (org.ScoutReports == null || org.ScoutReports.Count == 0) continue;

                StaffModifierSummary mods = StaffService.GetModifiers(state, org.Id);
                float dailyGain = 14f * mods.ScoutingSpeedMultiplier;

                for (int r = 0; r < org.ScoutReports.Count; r++)
                {
                    ScoutedPlayerReport rep = org.ScoutReports[r];
                    if (!rep.IsActivelyScouting || rep.Progress >= 100f) continue;

                    rep.Progress = Math.Min(100f, rep.Progress + dailyGain);
                    rep.LastUpdatedDateIso = currentDate.ToIsoString();
                    if (rep.Progress >= 100f)
                    {
                        rep.IsActivelyScouting = false;
                    }
                }
            }

            // 2. Return expired loans
            if (state.ActiveLoans != null)
            {
                for (int i = state.ActiveLoans.Count - 1; i >= 0; i--)
                {
                    ActiveLoanRecord loan = state.ActiveLoans[i];
                    GameDate returnDate = GameDate.Parse(loan.ReturnDateIso);
                    if (currentDate < returnDate) continue;

                    Player player = state.Players.Find(p => string.Equals(p.Id, loan.PlayerId, StringComparison.Ordinal));
                    if (player != null)
                    {
                        DetachFromTeam(state, player);
                        Team parentTeam = state.Teams.Find(t => string.Equals(t.Id, loan.ParentTeamId, StringComparison.Ordinal));
                        if (parentTeam != null)
                        {
                            AttachToTeam(player, parentTeam, player.PrimaryRole, RosterStatus.Substitute);
                        }
                        else
                        {
                            player.Status = RosterStatus.FreeAgent;
                        }
                        player.IsOnLoan = false;
                    }
                    state.ActiveLoans.RemoveAt(i);
                }
            }
        }

        public static TransferActionResult SignFreeAgent(
            WorldState state,
            string buyerOrgId,
            string buyerTeamId,
            string playerId,
            PlayerRole assignedRole,
            double offeredSalary,
            int contractYears,
            GameDate currentDate,
            IRandom rng)
        {
            Organization buyer = state?.Organizations.Find(o => string.Equals(o.Id, buyerOrgId, StringComparison.Ordinal));
            Team team = state?.Teams.Find(t => string.Equals(t.Id, buyerTeamId, StringComparison.Ordinal));
            Player player = state?.Players.Find(p => string.Equals(p.Id, playerId, StringComparison.Ordinal));

            if (buyer == null || team == null || player == null)
            {
                return Fail("Некорректные данные трансфера.");
            }

            if (player.Status != RosterStatus.FreeAgent)
            {
                return Fail($"{player.Nickname} не является свободным агентом.");
            }

            StaffModifierSummary mods = StaffService.GetModifiers(state, buyer.Id);
            double expectedSalary = EstimateExpectedSalary(player, buyer, state) * (1.0 - mods.NegotiationDiscount);
            if (offeredSalary < expectedSalary * 0.82)
            {
                return Fail($"Агент {player.Nickname} отклонил зарплату ${offeredSalary:N0}/мес (ожидает от ${expectedSalary:N0}/мес).");
            }

            if (buyer.Balance < offeredSalary)
            {
                return Fail("Недостаточно бюджета для первой выплаты контракта.");
            }

            buyer.Balance -= offeredSalary; // Signing bonus / first month advance
            AttachNewContract(player, buyer, team, assignedRole, offeredSalary, contractYears, currentDate, rng);
            RecordTransferNews(state, currentDate, buyer, $"{buyer.Name} signs free agent {player.Nickname}", $"{player.FullName} joins {team.Name} on a {contractYears}-year deal (${offeredSalary:N0}/mo).");

            return new TransferActionResult
            {
                Success = true,
                Message = $"{player.Nickname} подписан как свободный агент за ${offeredSalary:N0}/мес.",
                AgreedMonthlySalary = offeredSalary
            };
        }

        public static TransferActionResult MakeTransferOffer(
            WorldState state,
            string buyerOrgId,
            string buyerTeamId,
            string playerId,
            double offeredFee,
            double offeredSalary,
            int contractYears,
            PlayerRole assignedRole,
            GameDate currentDate,
            IRandom rng)
        {
            Organization buyer = state?.Organizations.Find(o => string.Equals(o.Id, buyerOrgId, StringComparison.Ordinal));
            Team buyerTeam = state?.Teams.Find(t => string.Equals(t.Id, buyerTeamId, StringComparison.Ordinal));
            Player player = state?.Players.Find(p => string.Equals(p.Id, playerId, StringComparison.Ordinal));

            if (buyer == null || buyerTeam == null || player == null)
            {
                return Fail("Некорректные данные предложения.");
            }

            if (player.Status == RosterStatus.Retired)
            {
                return Fail($"{player.Nickname} завершил карьеру.");
            }

            if (player.Status == RosterStatus.FreeAgent)
            {
                return SignFreeAgent(state, buyerOrgId, buyerTeamId, playerId, assignedRole, offeredSalary, contractYears, currentDate, rng);
            }

            if (string.Equals(player.OrganizationId, buyerOrgId, StringComparison.Ordinal))
            {
                return Fail("Игрок уже принадлежит вашей организации.");
            }

            Organization seller = state.Organizations.Find(o => string.Equals(o.Id, player.OrganizationId, StringComparison.Ordinal));
            if (buyer.Balance < offeredFee)
            {
                return Fail($"Недостаточно бюджета для трансфера (${offeredFee:N0} > ${buyer.Balance:N0}).");
            }

            // Seller club valuation check (BuyoutClause bypasses club refusal!)
            bool isBuyout = player.Contract != null && player.Contract.BuyoutClause > 0 && offeredFee >= player.Contract.BuyoutClause;
            double askingPrice = player.IsTransferListed ? player.MarketValue * 0.85 : player.MarketValue * 1.15;

            if (!isBuyout && offeredFee < askingPrice)
            {
                AddRumor(state, currentDate, player, buyer, $"Rumor: {buyer.Tag} bid ${offeredFee:N0} for {player.Nickname} rejected", 65);
                return Fail($"{seller?.Name ?? "Клуб"} отклонил ${offeredFee:N0} (запрос от ${askingPrice:N0}, либо выкуп ${player.Contract?.BuyoutClause:N0}).");
            }

            // Player personal contract check
            StaffModifierSummary mods = StaffService.GetModifiers(state, buyer.Id);
            double expectedSalary = EstimateExpectedSalary(player, buyer, state) * (1.0 - mods.NegotiationDiscount);
            if (offeredSalary < expectedSalary * 0.85)
            {
                AddRumor(state, currentDate, player, buyer, $"Talks stalled between {buyer.Tag} and {player.Nickname}'s agent", 78);
                return Fail($"Клуб согласовал сумму, но агент {player.Nickname} требует зарплату от ${expectedSalary:N0}/мес.");
            }

            // Execute permanent transfer
            buyer.Balance -= offeredFee;
            if (seller != null)
            {
                seller.Balance += offeredFee;
                if (seller.Media != null) seller.Media.MonthlyTransferIncomeTracker += offeredFee;
            }

            DetachFromTeam(state, player);
            CloseLatestCareerEntry(player, currentDate.Year);
            player.IsTransferListed = false;
            AttachNewContract(player, buyer, buyerTeam, assignedRole, offeredSalary, contractYears, currentDate, rng);

            string headline = isBuyout
                ? $"BUYOUT TRIGGERED: {buyer.Name} acquires {player.Nickname} for ${offeredFee:N0}"
                : $"OFFICIAL: {player.Nickname} transfers to {buyer.Name} (${offeredFee:N0})";
            RecordTransferNews(state, currentDate, buyer, headline, $"{player.FullName} departs {seller?.Name ?? "previous team"} to join {buyerTeam.Name}.");

            return new TransferActionResult
            {
                Success = true,
                Message = $"Трансфер завершён! {player.Nickname} перешёл за ${offeredFee:N0}.",
                AgreedTransferFee = offeredFee,
                AgreedMonthlySalary = offeredSalary
            };
        }

        public static TransferActionResult LoanPlayer(
            WorldState state,
            string borrowerOrgId,
            string borrowerTeamId,
            string playerId,
            int months,
            double loanFee,
            PlayerRole assignedRole,
            GameDate currentDate)
        {
            Organization borrower = state?.Organizations.Find(o => string.Equals(o.Id, borrowerOrgId, StringComparison.Ordinal));
            Team borrowerTeam = state?.Teams.Find(t => string.Equals(t.Id, borrowerTeamId, StringComparison.Ordinal));
            Player player = state?.Players.Find(p => string.Equals(p.Id, playerId, StringComparison.Ordinal));

            if (borrower == null || borrowerTeam == null || player == null || player.IsOnLoan)
            {
                return Fail("Аренда невозможна.");
            }

            if (string.IsNullOrEmpty(player.OrganizationId) || string.Equals(player.OrganizationId, borrowerOrgId, StringComparison.Ordinal))
            {
                return Fail("Можно арендовать только игрока другой организации.");
            }

            double minLoanFee = Math.Round((player.MarketValue * 0.08 * months) / 100.0) * 100.0;
            if (loanFee < minLoanFee || borrower.Balance < loanFee)
            {
                return Fail($"Для аренды на {months} мес. требуется от ${minLoanFee:N0}.");
            }

            Organization parentOrg = state.Organizations.Find(o => string.Equals(o.Id, player.OrganizationId, StringComparison.Ordinal));
            string parentTeamId = player.TeamId;

            borrower.Balance -= loanFee;
            if (parentOrg != null) parentOrg.Balance += loanFee;

            DetachFromTeam(state, player);
            player.IsOnLoan = true;
            AttachToTeam(player, borrowerTeam, assignedRole, RosterStatus.Substitute);

            state.ActiveLoans.Add(new ActiveLoanRecord
            {
                PlayerId = player.Id,
                ParentOrgId = parentOrg?.Id ?? string.Empty,
                ParentTeamId = parentTeamId,
                BorrowingOrgId = borrower.Id,
                BorrowingTeamId = borrowerTeam.Id,
                ReturnDateIso = currentDate.AddMonths(months).ToIsoString(),
                MonthlySalaryShare = player.Contract?.MonthlySalary ?? 1000
            });

            RecordTransferNews(state, currentDate, borrower, $"{borrower.Tag} signs {player.Nickname} on {months}-month loan", $"Loan fee agreed at ${loanFee:N0}.");

            return new TransferActionResult
            {
                Success = true,
                Message = $"{player.Nickname} взят в аренду на {months} мес. за ${loanFee:N0}.",
                AgreedTransferFee = loanFee
            };
        }

        public static TransferActionResult RenewContract(
            WorldState state,
            string orgId,
            string playerId,
            double newSalary,
            int newYears,
            GameDate currentDate,
            IRandom rng)
        {
            Organization org = state?.Organizations.Find(o => string.Equals(o.Id, orgId, StringComparison.Ordinal));
            Player player = state?.Players.Find(p => string.Equals(p.Id, playerId, StringComparison.Ordinal));
            if (org == null || player == null || !string.Equals(player.OrganizationId, orgId, StringComparison.Ordinal))
            {
                return Fail("Игрок не принадлежит вашей организации.");
            }

            StaffModifierSummary mods = StaffService.GetModifiers(state, orgId);
            double expected = EstimateExpectedSalary(player, org, state) * (1.0 - mods.NegotiationDiscount);
            if (newSalary < expected * 0.85)
            {
                return Fail($"{player.Nickname} отклонил продление на ${newSalary:N0}/мес (ожидает от ${expected:N0}/мес).");
            }

            player.Contract = new PlayerContract
            {
                MonthlySalary = newSalary,
                BuyoutClause = Math.Round((player.MarketValue * rng.Range(1.35f, 1.95f)) / 100.0) * 100.0,
                SignedDateIso = currentDate.ToIsoString(),
                ExpiryDateIso = currentDate.AddYears(newYears).ToIsoString()
            };
            player.Morale = Math.Min(99f, player.Morale + 6f);

            return new TransferActionResult
            {
                Success = true,
                Message = $"Контракт {player.Nickname} продлён на {newYears} г. (${newSalary:N0}/мес).",
                AgreedMonthlySalary = newSalary
            };
        }

        public static TransferActionResult ReleasePlayer(WorldState state, string orgId, string playerId, GameDate currentDate)
        {
            Organization org = state?.Organizations.Find(o => string.Equals(o.Id, orgId, StringComparison.Ordinal));
            Player player = state?.Players.Find(p => string.Equals(p.Id, playerId, StringComparison.Ordinal));
            if (org == null || player == null || !string.Equals(player.OrganizationId, orgId, StringComparison.Ordinal))
            {
                return Fail("Игрок не найден в организации.");
            }

            double severance = Math.Round(((player.Contract?.MonthlySalary ?? 500) * 2.0) / 50.0) * 50.0;
            org.Balance -= severance;
            DetachFromTeam(state, player);
            CloseLatestCareerEntry(player, currentDate.Year);
            player.OrganizationId = string.Empty;
            player.TeamId = string.Empty;
            player.Status = RosterStatus.FreeAgent;
            player.IsTransferListed = false;
            player.Contract = new PlayerContract();

            RecordTransferNews(state, currentDate, org, $"{org.Tag} parts ways with {player.Nickname}", $"{player.FullName} becomes a free agent (severance ${severance:N0}).");

            return new TransferActionResult
            {
                Success = true,
                Message = $"{player.Nickname} освобождён (компенсация ${severance:N0})."
            };
        }

        public static void SetTransferListed(WorldState state, string orgId, string playerId, bool listed, GameDate currentDate)
        {
            Organization org = state?.Organizations.Find(o => string.Equals(o.Id, orgId, StringComparison.Ordinal));
            Player player = state?.Players.Find(p => string.Equals(p.Id, playerId, StringComparison.Ordinal));
            if (org == null || player == null || !string.Equals(player.OrganizationId, orgId, StringComparison.Ordinal)) return;

            player.IsTransferListed = listed;
            if (listed)
            {
                AddRumor(state, currentDate, player, org, $"{player.Nickname} transfer-listed by {org.Name}", 95);
            }
        }

        public static double EstimateExpectedSalary(Player player, Organization targetOrg, WorldState state)
        {
            double base2025 = Math.Pow(Math.Max(1.0, player.OverallRating - 35.0), 2.15) * 4.5;
            double repFactor = targetOrg != null && targetOrg.Reputation < 400 ? 1.15 : 0.96;
            double ambitionFactor = 0.90 + (player.Mental.Ambition / 100.0) * 0.25;
            double raw = base2025 * repFactor * ambitionFactor * state.ActiveRuleset.EconomyScaleMultiplier;
            return Math.Max(400.0, Math.Round(raw / 50.0) * 50.0);
        }

        private static void AttachNewContract(
            Player player,
            Organization org,
            Team team,
            PlayerRole assignedRole,
            double monthlySalary,
            int contractYears,
            GameDate currentDate,
            IRandom rng)
        {
            RosterStatus status = team.StarterSlots.Count < 5 ? RosterStatus.Starter : RosterStatus.Substitute;
            AttachToTeam(player, team, assignedRole, status);
            player.OrganizationId = org.Id;
            player.Contract = new PlayerContract
            {
                MonthlySalary = monthlySalary,
                BuyoutClause = Math.Round((player.MarketValue * rng.Range(1.30f, 1.85f)) / 100.0) * 100.0,
                SignedDateIso = currentDate.ToIsoString(),
                ExpiryDateIso = currentDate.AddYears(contractYears).ToIsoString()
            };
            player.CareerHistory.Add(new CareerHistoryEntry
            {
                TeamName = team.Name,
                OrganizationId = org.Id,
                FromYear = currentDate.Year,
                ToYear = 0,
                Role = assignedRole,
                MapsPlayed = 0,
                AverageRating = 1.00f
            });
        }

        private static void AttachToTeam(Player player, Team team, PlayerRole role, RosterStatus status)
        {
            player.OrganizationId = team.OrganizationId;
            player.TeamId = team.Id;
            player.Status = status;

            if (!team.RosterPlayerIds.Contains(player.Id))
            {
                team.RosterPlayerIds.Add(player.Id);
            }

            if (status == RosterStatus.Starter && !team.StarterSlots.Exists(s => s.PlayerId == player.Id))
            {
                team.StarterSlots.Add(new TeamRoleSlot { PlayerId = player.Id, AssignedRole = role });
            }
        }

        private static void DetachFromTeam(WorldState state, Player player)
        {
            if (!string.IsNullOrEmpty(player.TeamId))
            {
                Team oldTeam = state.Teams.Find(t => string.Equals(t.Id, player.TeamId, StringComparison.Ordinal));
                if (oldTeam != null)
                {
                    oldTeam.RosterPlayerIds.Remove(player.Id);
                    oldTeam.StarterSlots.RemoveAll(s => string.Equals(s.PlayerId, player.Id, StringComparison.Ordinal));
                }
            }
        }

        private static void CloseLatestCareerEntry(Player player, int year)
        {
            if (player.CareerHistory != null && player.CareerHistory.Count > 0)
            {
                CareerHistoryEntry latest = player.CareerHistory[player.CareerHistory.Count - 1];
                if (latest.ToYear == 0) latest.ToYear = year;
            }
        }

        private static void AddRumor(WorldState state, GameDate date, Player p, Organization org, string headline, int credibility)
        {
            state.TransferRumors.Insert(0, new TransferRumor
            {
                Id = "rum_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                DateIso = date.ToIsoString(),
                PlayerId = p.Id,
                PlayerNickname = p.Nickname,
                TargetOrgId = org?.Id ?? string.Empty,
                TargetOrgName = org?.Name ?? string.Empty,
                Headline = headline,
                Credibility = credibility
            });
            if (state.TransferRumors.Count > 40)
            {
                state.TransferRumors.RemoveRange(40, state.TransferRumors.Count - 40);
            }
        }

        private static void RecordTransferNews(WorldState state, GameDate date, Organization org, string headline, string body)
        {
            state.NewsFeed.Insert(0, new NewsItem
            {
                Id = "news_tr_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                DateIso = date.ToIsoString(),
                Category = NewsCategory.Transfer,
                Headline = headline,
                Body = body,
                RelatedOrgId = org.Id
            });
        }

        private static TransferActionResult Fail(string msg) => new TransferActionResult { Success = false, Message = msg };
    }
}
