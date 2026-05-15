using System;
using System.Collections.Generic;
using System.Text;

namespace CvParser.Models
{
        public sealed class CvAnalysisResult
        {
                public string FilePath { get; set; } = string.Empty;
                public string FileName { get; set; } = string.Empty;
                public string CandidateName { get; set; } = string.Empty;
                public string Email { get; set; } = string.Empty;
                public string Phone { get; set; } = string.Empty;

                public int YearsOfExperience { get; set; }

                public List<string> MatchedRequiredSkills { get; set; } = new();
                public List<string> MissingRequiredSkills { get; set; } = new();
                public List<string> MatchedNiceToHaveSkills { get; set; } = new();

                public double TotalScore { get; set; }
                public double RequiredSkillScore { get; set; }
                public double NiceToHaveSkillScore { get; set; }
                public double ExperienceScore { get; set; }


                public string Error { get; set; } = string.Empty;

                public string MatchedRequiredSkillsText => string.Join(", ", MatchedRequiredSkills);
                public string MissingRequiredSkillsText => string.Join(", ", MissingRequiredSkills);
                public string MatchedNiceToHaveSkillsText => string.Join(", ", MatchedNiceToHaveSkills);
        }
}
