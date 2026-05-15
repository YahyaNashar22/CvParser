using System;
using System.Collections.Generic;
using System.Text;

namespace CvParser.Models
{
        public sealed class PythonParserResponse
        {
                public bool Success { get; set; }
                public string Error { get; set; } = string.Empty;
                public List<CvAnalysisResult> Results { get; set; } = new();
        }
}
