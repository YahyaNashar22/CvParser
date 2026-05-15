using CvParser.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace CvParser.Services
{
        public sealed class PythonParserService
        {
                private readonly JsonSerializerOptions _jsonOptions = new()
                {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        PropertyNameCaseInsensitive = true,
                        WriteIndented = true
                };

                public async Task<IReadOnlyList<CvAnalysisResult>> AnalyzeAsnyc(AnalyzeRequest request, CancellationToken cancellationToken = default)
                {
                        string appRoot = AppContext.BaseDirectory;

                        string solutionRoot = FindSolutionRoot(appRoot);

                        string pythonEnginePath = Path.Combine(solutionRoot, "PythonEngine");
                        string pythonExePath = Path.Combine(pythonEnginePath, "venv", "Scripts", "python.exe");
                        string parserPath = Path.Combine(pythonEnginePath, "parser.py");

                        ValidatePythonEngine(pythonExePath, parserPath);

                        string tempRequestFile = Path.Combine(Path.GetTempPath(), $"cv-parser-request-{Guid.NewGuid():N}.json");

                        try
                        {
                                string requestJson = JsonSerializer.Serialize(request, _jsonOptions);
                                await File.WriteAllTextAsync(tempRequestFile, requestJson, cancellationToken);

                                string output = await RunPythonProcessAsync(
                                        pythonExePath,
                                        parserPath,
                                        tempRequestFile,
                                        pythonEnginePath,
                                        cancellationToken
                                        );

                                var response = JsonSerializer.Deserialize<PythonParserResponse>(output, _jsonOptions);

                                if (response is null)
                                {
                                        throw new InvalidOperationException("Pyhton returned an empty or invalid reponse.");
                                }

                                if (!response.Success)
                                {
                                        throw new InvalidOperationException(response.Error);
                                }

                                return response.Results;
                        }
                        finally
                        {
                                if (File.Exists(tempRequestFile))
                                {
                                        File.Delete(tempRequestFile);
                                }
                        }
                }


                private static async Task<string> RunPythonProcessAsync(string pythonExePath, string parserPath, string requestFilePath, string workingDirectory, CancellationToken cancellationToken)
                {
                        var startInfo = new ProcessStartInfo
                        {
                                FileName = pythonExePath,
                                Arguments = $"\"{parserPath}\" --input \"{requestFilePath}\"",
                                WorkingDirectory = workingDirectory,
                                UseShellExecute = false,
                                RedirectStandardOutput = true,
                                RedirectStandardError = true,
                                CreateNoWindow = true
                        };

                        using var process = new Process
                        {
                                StartInfo = startInfo,
                                EnableRaisingEvents = true
                        };

                        process.Start();

                        string stdout = await process.StandardOutput.ReadToEndAsync(cancellationToken);
                        string stderr = await process.StandardError.ReadToEndAsync(cancellationToken);

                        await process.WaitForExitAsync(cancellationToken);

                        if (process.ExitCode != 0)
                        {
                                throw new InvalidOperationException($"Python parser failed. Exit code: {process.ExitCode}. Error: {stderr}");
                        }

                        if (string.IsNullOrWhiteSpace(stdout))
                        {
                                throw new InvalidOperationException($"Python parser returned no output. Error: {stderr}");
                        }

                        return stdout;
                }

                private static void ValidatePythonEngine(string pythonExePath, string parserPath)
                {
                        if (!File.Exists(pythonExePath))
                        {
                                throw new FileNotFoundException($"Python executable was not found. Expected path: {pythonExePath}");
                        }

                        if (!File.Exists(parserPath))
                        {
                                throw new FileNotFoundException($"Parser script was not found. Expected path: {parserPath}");
                        }
                }


                private static string FindSolutionRoot(string startPath)
                {
                        var directory = new DirectoryInfo(startPath);

                        while (directory is not null)
                        {
                                bool hasPythonEngine = Directory.Exists(Path.Combine(directory.FullName, "PythonEngine"));

                                if (hasPythonEngine)
                                {
                                        return directory.FullName;
                                }

                                directory = directory.Parent;
                        }

                        throw new DirectoryNotFoundException("Could not find solution root containing PythonEngine folder");
                }
        }
}
