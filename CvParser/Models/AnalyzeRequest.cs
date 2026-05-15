using System;
using System.Collections.Generic;
using System.Text;

namespace CvParser.Models
{
        public sealed class AnalyzeRequest
        {
                public List<string> FilePaths { get; set; } = new();
                public AnalyzeCriteria Criteria { get; set; } = new();
        }

        public sealed class AnalyzeCriteria
        {
                public List<string> RequiredSkills { get; set; } = new();
                public List<string> NiceToHaveSkills { get; set; } = new();
                public int MinimumYearsExperience { get; set; }
        }

}
