using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CBE_Speaker_Manager.Models;
using Microsoft.EntityFrameworkCore;

namespace CBE_Speaker_Manager.Services.Import;

/// <summary>
/// Detects duplicate speakers and calculates confidence scores
/// </summary>
public class DuplicateDetector
{
    private readonly CBEContext _context;

    public DuplicateDetector(CBEContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Checks if an imported speaker matches an existing speaker in the database
    /// </summary>
    public async Task<List<DuplicateMatch>> FindMatchesAsync(ImportSpeaker importSpeaker)
    {
        var matches = new List<DuplicateMatch>();

        if (string.IsNullOrWhiteSpace(importSpeaker.Name))
            return matches;

        var existingSpeakers = await _context.Speakers
            .Include(s => s.Aliases)
            .ToListAsync();

        foreach (var existing in existingSpeakers)
        {
            var match = CalculateMatch(importSpeaker, existing);
            if (match != null)
            {
                matches.Add(match);
            }
        }

        return matches.OrderByDescending(m => m.ConfidenceScore).ToList();
    }

    private DuplicateMatch? CalculateMatch(ImportSpeaker importSpeaker, Speaker existingSpeaker)
    {
        var importName = importSpeaker.Name.Trim().ToLower();
        var existingName = existingSpeaker.Name.Trim().ToLower();
        var importOrg = importSpeaker.Affiliation?.Trim().ToLower() ?? string.Empty;
        var existingOrg = existingSpeaker.Affiliation?.Trim().ToLower() ?? string.Empty;

        double score = 0;
        MatchReason reason = MatchReason.ExactName;
        var explanations = new List<string>();

        if (importName == existingName)
        {
            score = 0.95;
            reason = MatchReason.ExactName;
            explanations.Add("Exact name match");
        }
        else if (NicknameMapper.AreNameVariants(importSpeaker.Name, existingSpeaker.Name))
        {
            score = 0.75;
            reason = MatchReason.NicknameMatch;
            explanations.Add("Nickname variant");

            if (!string.IsNullOrEmpty(importOrg) && !string.IsNullOrEmpty(existingOrg) &&
                (importOrg.Contains(existingOrg, StringComparison.OrdinalIgnoreCase) ||
                existingOrg.Contains(importOrg, StringComparison.OrdinalIgnoreCase)))
            {
                score = 0.90;
                reason = MatchReason.CombinedFactors;
                explanations.Add("Same organization");
            }
        }
        else
        {
            var nameSimilarity = CalculateStringSimilarity(importName, existingName);
            if (nameSimilarity > 0.85)
            {
                score = nameSimilarity * 0.8;
                reason = MatchReason.FuzzyName;
                explanations.Add("Fuzzy name match: " + (nameSimilarity * 100).ToString("0") + "%");
            }
        }

        if (!string.IsNullOrEmpty(importOrg) && !string.IsNullOrEmpty(existingOrg))
        {
            if (importOrg == existingOrg)
            {
                if (score > 0)
                {
                    score += 0.10;
                    explanations.Add("Exact organization match");
                }
                else
                {
                    score = 0.40;
                    reason = MatchReason.SameOrgOnly;
                    explanations.Add("Same organization only");
                }
            }
            else if (importOrg.Contains(existingOrg, StringComparison.OrdinalIgnoreCase) ||
                     existingOrg.Contains(importOrg, StringComparison.OrdinalIgnoreCase))
            {
                if (score > 0)
                {
                    score += 0.05;
                    explanations.Add("Similar organization");
                }
            }
        }

        score = Math.Min(score, 0.98);

        ConfidenceLevel confidenceLevel;
        if (score >= 0.85)
            confidenceLevel = ConfidenceLevel.High;
        else if (score >= 0.60)
            confidenceLevel = ConfidenceLevel.Medium;
        else
            confidenceLevel = ConfidenceLevel.Low;

        return new DuplicateMatch
        {
            ImportSpeaker = importSpeaker,
            ExistingSpeaker = existingSpeaker,
            ConfidenceLevel = confidenceLevel,
            MatchReason = reason,
            ConfidenceScore = score,
            Explanation = string.Join(", ", explanations)
        };
    }

    private double CalculateStringSimilarity(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1)) return string.IsNullOrEmpty(s2) ? 1.0 : 0.0;
        if (string.IsNullOrEmpty(s2)) return 0.0;

        var distance = CalculateLevenshteinDistance(s1, s2);
        var maxLen = Math.Max(s1.Length, s2.Length);
        return 1.0 - ((double)distance / maxLen);
    }

    private int CalculateLevenshteinDistance(string s1, string s2)
    {
        var len1 = s1.Length;
        var len2 = s2.Length;

        if (len1 == 0) return len2;
        if (len2 == 0) return len1;
        if (s1 == s2) return 0;

        var matrix = new int[len1 + 1, len2 + 1];

        for (var i = 0; i <= len1; i++) matrix[i, 0] = i;
        for (var j = 0; j <= len2; j++) matrix[0, j] = j;

        for (var i = 1; i <= len1; i++)
        {
            for (var j = 1; j <= len2; j++)
            {
                var cost = (s2[j - 1] == s1[i - 1]) ? 0 : 1;
                matrix[i, j] = Math.Min(
                    Math.Min(matrix[i - 1, j] + 1, matrix[i, j - 1] + 1),
                    matrix[i - 1, j - 1] + cost);
            }
        }

        return matrix[len1, len2];
    }
}

public class DuplicateMatch
{
    public ImportSpeaker ImportSpeaker { get; set; } = null!;
    public Speaker ExistingSpeaker { get; set; } = null!;
    public ConfidenceLevel ConfidenceLevel { get; set; }
    public MatchReason MatchReason { get; set; }
    public double ConfidenceScore { get; set; }
    public string Explanation { get; set; } = string.Empty;
}
