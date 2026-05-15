using CvParser.Models;
using CvParser.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Input;
using System.Windows.Media;

namespace CvParser.ViewModels
{
        public sealed class MainViewModel : INotifyPropertyChanged
        {
                private readonly FileDialogService _fileDialogService;
                private readonly PythonParserService _pythonParserService;

                private string _requiredSkillsInput = "Typescript, Nest, React, Mongo";
                private string _niceToHaveSkillsInput = "Flutter, AWS, Docker";
                private string _minimumYearsExperienceInput = "2";
                private string _statusMessage = "Ready.";
                private bool _isAnalyzing;

                public MainViewModel()
                {
                        _fileDialogService = new FileDialogService();
                        _pythonParserService = new PythonParserService();

                        SelectedFiles = new ObservableCollection<string>();
                        Results = new ObservableCollection<CvAnalysisResult>();

                        SelectFilesCommand = new RelayCommand(_ => SelectFiles(), _ => !_isAnalyzing);
                        AnalyzeCommand = new RelayCommand(async _ => await AnalyzeAsync(), _ => CanAnalyze());
                        ClearCommand = new RelayCommand(_ => Clear(), _ => !_isAnalyzing);
                }

                public event PropertyChangedEventHandler? PropertyChanged;

                public ObservableCollection<string> SelectedFiles { get; }
                public ObservableCollection<CvAnalysisResult> Results { get; }

                public ICommand SelectFilesCommand { get; }
                public ICommand AnalyzeCommand { get; }
                public ICommand ClearCommand { get;  }

                public string RequiredSkillsInput
                {
                        get => _requiredSkillsInput;
                        set
                        {
                                _requiredSkillsInput = value;
                                OnPropertyChanged();
                                RaiseCommandStates();
                        }
                }

                public string NiceToHaveSkillsInput
                {
                        get => _niceToHaveSkillsInput;
                        set
                        {
                                _niceToHaveSkillsInput = value;
                                OnPropertyChanged();
                        }
                }

                public string MinimumYearsExperienceInput
                {
                        get => _minimumYearsExperienceInput;
                        set
                        {
                                _minimumYearsExperienceInput = value;
                                OnPropertyChanged();
                                RaiseCommandStates();
                        }
                }

                public string StatusMessage
                {
                        get => _statusMessage;
                        set
                        {
                                _statusMessage = value;
                                OnPropertyChanged();
                        }
                }

                public bool IsAnalyzing
                {
                        get => _isAnalyzing;
                        set
                        {
                                _isAnalyzing = value;
                                OnPropertyChanged();
                                RaiseCommandStates();
                        }
                }

                private void SelectFiles()
                {
                        IReadOnlyList<string> files = _fileDialogService.SelectCvFiles();

                        if (files.Count == 0)
                        {
                                return;
                        }

                        SelectedFiles.Clear();

                        foreach (string file in files)
                        {
                                SelectedFiles.Add(file);
                        }

                        StatusMessage = $"{SelectedFiles.Count} CV file(s) selected.";
                        RaiseCommandStates();
                }

                private async Task AnalyzeAsync()
                {
                        try
                        {
                                IsAnalyzing = true;
                                Results.Clear();
                                StatusMessage = "Analyzing CVs...";

                                AnalyzeRequest request = BuildAnalyzeRequest();

                                IReadOnlyList<CvAnalysisResult> results = await _pythonParserService.AnalyzeAsnyc(request);

                                foreach (CvAnalysisResult result in results)
                                {
                                        Results.Add(result);
                                }

                                StatusMessage = $"Analysis completed. {Results.Count} result(s) found.";
                        }
                        catch (Exception ex)
                        {
                                StatusMessage = $"Error: {ex.Message}";
                        }
                        finally
                        {
                                IsAnalyzing = false;
                        }
                }

                private AnalyzeRequest BuildAnalyzeRequest()
                {
                        int minimumYears = 0;

                        if (!int.TryParse(MinimumYearsExperienceInput, out minimumYears))
                        {
                                minimumYears = 0;
                        }

                        return new AnalyzeRequest
                        {
                                FilePaths = SelectedFiles.ToList(),
                                Criteria = new AnalyzeCriteria
                                {
                                        RequiredSkills = ParseCommaSeparatedInput(RequiredSkillsInput),
                                        NiceToHaveSkills = ParseCommaSeparatedInput(NiceToHaveSkillsInput),
                                        MinimumYearsExperience = minimumYears
                                }
                        };
                }


                private static List<string> ParseCommaSeparatedInput(string input)
                {
                        if (string.IsNullOrWhiteSpace(input))
                        {
                                return new List<string>();
                        }

                        return input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                }

                private bool CanAnalyze()
                {
                        return !IsAnalyzing && SelectedFiles.Count > 0 && !string.IsNullOrWhiteSpace(RequiredSkillsInput);
                }


                private void Clear()
                {
                        SelectedFiles.Clear();
                        Results.Clear();

                        StatusMessage = "Cleared.";
                        RaiseCommandStates();
                }

                private void RaiseCommandStates()
                {
                        if (SelectFilesCommand is RelayCommand selectFiles)
                        {
                                selectFiles.RaiseCanExecuteChanged();
                        }

                        if (AnalyzeCommand is RelayCommand analyze)
                        {
                                analyze.RaiseCanExecuteChanged();
                        }

                        if (ClearCommand is RelayCommand clear)
                        {
                                clear.RaiseCanExecuteChanged();
                        }
                }


                private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
                {
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
                }
        }
}
