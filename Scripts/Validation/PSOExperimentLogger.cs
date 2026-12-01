using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Collections.Generic;
using UnityEngine;

public static class PSOExperimentLogger
{
    private const float SuccessThreshold = 1e-3f;

    private static string ResultsPath =>
        Path.Combine(
            Application.persistentDataPath,
            "pso_unity_results.csv"
        );

    private static string ConvergencePath =>
        Path.Combine(
            Application.persistentDataPath,
            "pso_unity_convergence.csv"
        );

    public static void SaveRun(
        string function,
        int run,
        int seed,
        int dimensions,
        int population,
        int iterations,
        float w,
        float c1,
        float c2,
        float bestFitness,
        List<float> convergence,
        float executionTimeMs = 0f,
        float avgFPS = 0f,
        float onePercentLowFPS = 0f,
        float peakMemoryMB = 0f,
        double reconstructedFitness = 0.0,
        double explainedVariance2D = 100.0,
        double meanReconError = 0.0,
        double maxReconError = 0.0,
        double pcaTimeMs = 0.0,
        float meshGenTimeMs = 0f
    )
    {
        float error = Mathf.Abs(bestFitness);

        int iterationsToThreshold = -1;

        for (int i = 0; i < convergence.Count; i++)
        {
            if (Mathf.Abs(convergence[i]) < SuccessThreshold)
            {
                iterationsToThreshold = i;
                break;
            }
        }

        bool success = error < SuccessThreshold;

        string header =
            "Function,Run,Seed,Dimensions,Population," +
            "Iterations,W,C1,C2,BestFitness,Error," +
            "Success,IterationsToThreshold," +
            "ExecutionTimeMs,AvgFPS,OnePercentLowFPS,PeakMemoryMB," +
            "ReconstructedFitness,ExplainedVariance2D,MeanReconError," +
            "MaxReconError,PCATimeMs,MeshGenTimeMs";

        if (!File.Exists(ResultsPath))
        {
            File.WriteAllText(
                ResultsPath,
                header + Environment.NewLine
            );
        }

        string row = string.Join(",", new string[]
        {
            function,
            run.ToString(),
            seed.ToString(),
            dimensions.ToString(),
            population.ToString(),
            iterations.ToString(),
            Format(w),
            Format(c1),
            Format(c2),
            Format(bestFitness),
            Format(error),
            success ? "true" : "false",
            iterationsToThreshold.ToString(),
            executionTimeMs.ToString("F2", CultureInfo.InvariantCulture),
            avgFPS.ToString("F1", CultureInfo.InvariantCulture),
            onePercentLowFPS.ToString("F1", CultureInfo.InvariantCulture),
            peakMemoryMB.ToString("F2", CultureInfo.InvariantCulture),  
            reconstructedFitness.ToString("R", CultureInfo.InvariantCulture),
            explainedVariance2D.ToString("F2", CultureInfo.InvariantCulture),
            meanReconError.ToString("E4", CultureInfo.InvariantCulture),
            maxReconError.ToString("E4", CultureInfo.InvariantCulture),
            pcaTimeMs.ToString("F3", CultureInfo.InvariantCulture),
            meshGenTimeMs.ToString("F2", CultureInfo.InvariantCulture)
        });

        File.AppendAllText(
            ResultsPath,
            row + Environment.NewLine
        );

        // Cabeçalho corrigido para bater exatamente com a ordem dos dados abaixo:
        string convergenceHeader =
            "Function,Run,Seed,W,Population,Iteration,C1,C2,GBest";

        if (!File.Exists(ConvergencePath))
        {
            File.WriteAllText(
                ConvergencePath,
                convergenceHeader + Environment.NewLine
            );
        }

        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < convergence.Count; i++)
        {
            builder.AppendLine(string.Join(",", new string[]
            {
                function,
                run.ToString(),
                seed.ToString(),
                Format(w),
                population.ToString(),
                i.ToString(),
                Format(c1),
                Format(c2),
                Format(convergence[i])
            }));
        }

        File.AppendAllText(
            ConvergencePath,
            builder.ToString()
        );

        Debug.Log(
            $"Experimento exportado: {function}, execução {run}"
        );
    }

    private static string Format(float value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
}
