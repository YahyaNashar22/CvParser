using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Text;

namespace CvParser.Services
{
        public sealed class FileDialogService
        {
                public IReadOnlyList<string> SelectCvFiles()
                {
                        var dialog = new OpenFileDialog
                        {
                                Title = "Select CV Files",
                                Filter = "CV Files (*.pdf;*.docx;*.txt)|*.pdf;*.docx;*.txt",
                                Multiselect = true
                        };

                        bool? result = dialog.ShowDialog();

                        if (result != true)
                        {
                                return Array.Empty<string>();
                        }

                        return dialog.FileNames;
                }
        }
}
