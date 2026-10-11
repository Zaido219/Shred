
using Shred.App.Core.Abstractions;
using Shred.App.Core.Models;
using System;
using System.Collections.Generic;

namespace Shred.App.Core.Heuristics
{
    internal class LocalHeuristicScorer : IFileScorer
    {
        public EvaluationResult Evaluate(FileMetadata file)
        {
            ArgumentNullException.ThrowIfNull(file);

            int score = 0;
            var reasons = new List<string>();

            // 1. File age: older files receive more points.
            var age = DateTime.UtcNow - file.CreationTime.ToUniversalTime();

            if (age.TotalDays >= 180)
            {
                score += 35;
                reasons.Add("The file is over six months old.");
            }
            else if (age.TotalDays >= 90)
            {
                score += 20;
                reasons.Add("The file is over three months old.");
            }
            else if (age.TotalDays >= 30)
            {
                score += 10;
                reasons.Add("The file is over one month old.");
            }

            // 2. Last access: reward files that have not
            // been accessed for a long time.
            var lastAccessAge =
                DateTime.UtcNow - file.LastAccessTime.ToUniversalTime();

            if (lastAccessAge.TotalDays >= 180)
            {
                score += 35;
                reasons.Add("The file has not been accessed for six months.");
            }
            else if (lastAccessAge.TotalDays >= 90)
            {
                score += 20;
                reasons.Add("The file has not been accessed for three months.");
            }
            else if (lastAccessAge.TotalDays >= 30)
            {
                score += 10;
                reasons.Add("The file has not been accessed for one month.");
            }

            // 3. File size: larger files can reclaim more space.
            double sizeInGb = file.FileSizeBytes / (1024d * 1024 * 1024);

            if (sizeInGb >= 1)
            {
                score += 20;
                reasons.Add("The file occupies at least 1 GB.");
            }
            else if (file.FileSizeBytes >= 100 * 1024 * 1024)
            {
                score += 10;
                reasons.Add("The file occupies at least 100 MB.");
            }

            // 4. File type: installers and archives may be
            // worth reviewing, but are not automatically disposable.
            string extension = file.Extension.ToLowerInvariant();

            if (extension is ".exe" or ".msi" or ".zip" or ".rar" or ".7z")
            {
                score += 10;
                reasons.Add("The file is an installer or archive.");
            }

            // Keep the score within the documented 0–100 range.
            score = Math.Clamp(score, 0, 100);

            string evaluation = score switch
            {
                >= 80 => "Strong cleanup candidate",
                >= 60 => "Worth reviewing",
                >= 30 => "Possible cleanup candidate",
                _ => "Low cleanup priority"
            };

            string reason = reasons.Count > 0
                ? string.Join(" ", reasons)
                : "The file does not strongly match the cleanup criteria.";

            return new EvaluationResult
            {
                Score = score,
                Evaluation = evaluation,
                Reason = reason
            };
        }
    }
}
