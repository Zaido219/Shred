using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Shred.App.Core.Models
{
    internal class EvaluationResult
    {
        internal string FilePath { get; init; } = string.Empty;
        internal double Score { get; init; }
        internal string Evaluation { get; init; } = string.Empty;
        internal string Reason { get; init; } = string.Empty;
    }
}
