using Shred.App.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// defines the contract for evaluating and scoring files based on specific criteria
// note: what your seeing here is not the final implementation
namespace Shred.App.Core.Abstractions
{
    internal interface IFileScorer
    {
        // no need to give file path,FileMetadata already contains the file path and other metadata
        EvaluationResult EvaluateFile(FileMetadata file);
    }
}
