using System;
using System.Collections.Generic;
using System.Linq;

namespace DiscordQuestLauncher
{
    internal static class GameSearch
    {
        public static IEnumerable<GameEntry> Find(IEnumerable<GameEntry> games, string query)
        {
            string key = Normalize(query);
            if (key.Length == 0) return games;
            return games.Select(game => new { Game = game, Score = Score(Normalize(game.Name), key) })
                .Where(hit => hit.Score >= 0)
                .OrderBy(hit => hit.Score)
                .ThenBy(hit => hit.Game.Name.Length)
                .ThenBy(hit => hit.Game.Name, StringComparer.OrdinalIgnoreCase)
                .Select(hit => hit.Game);
        }

        private static string Normalize(string value)
        {
            return new string(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        }

        private static int Score(string name, string query)
        {
            if (name == query) return 0;
            if (name.StartsWith(query, StringComparison.Ordinal)) return 1;
            if (name.Contains(query)) return 2;
            // Short abbreviations stay precise; longer searches allow more errors.
            if (query.Length < 4) return -1;
            int allowance = query.Length >= 8 ? 2 : 1;
            if (name.Length < query.Length - allowance) return -1;
            int distance = SubstringDistance(name, query);
            return distance <= allowance ? 10 + distance : -1;
        }

        // Edit distance to any part of the title. A free title prefix/suffix keeps
        // partial searches useful; adjacent swapped letters count as one typo.
        private static int SubstringDistance(string name, string query)
        {
            int[] older = new int[query.Length + 1];
            int[] previous = Enumerable.Range(0, query.Length + 1).ToArray();
            int[] current = new int[query.Length + 1];
            int best = query.Length;
            for (int i = 1; i <= name.Length; i++)
            {
                current[0] = 0;
                for (int j = 1; j <= query.Length; j++)
                {
                    int cost = name[i - 1] == query[j - 1] ? 0 : 1;
                    current[j] = Math.Min(previous[j] + 1,
                        Math.Min(current[j - 1] + 1, previous[j - 1] + cost));
                    if (i > 1 && j > 1 && name[i - 1] == query[j - 2] && name[i - 2] == query[j - 1])
                        current[j] = Math.Min(current[j], older[j - 2] + 1);
                }
                best = Math.Min(best, current[query.Length]);
                int[] spare = older;
                older = previous;
                previous = current;
                current = spare;
            }
            return best;
        }
    }
}
