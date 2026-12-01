
using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class FunctionValidation : MonoBehaviour
{
    [ContextMenu("Executar validacao das funcoes")]
    public void ValidateFunctions()
    {
        string inputPath = Path.GetFullPath(
            Path.Combine(Application.dataPath, "../function_test_inputs.csv")
        );

        string outputPath = Path.GetFullPath(
            Path.Combine(Application.dataPath, "../csharp_function_results.csv")
        );

        if (!File.Exists(inputPath))
        {
            Debug.LogError("Arquivo de entrada nao encontrado: " + inputPath);
            return;
        }

        string[] lines = File.ReadAllLines(inputPath);

        StringBuilder output = new StringBuilder();

        output.AppendLine("Function,Point,CSharpFitness");

        int count = 0;

        for (int i = 1; i < lines.Length; i++)
        {
            string[] fields = lines[i].Split(',');

            string functionName = fields[0];

            int pointIndex = int.Parse(
                fields[1],
                CultureInfo.InvariantCulture
            );

            double x0 = double.Parse(
                fields[2],
                CultureInfo.InvariantCulture
            );

            double x1 = double.Parse(
                fields[3],
                CultureInfo.InvariantCulture
            );

            double[] point = { x0, x1 };

            double fitness = EvaluateFunction(
                functionName,
                point
            );

            output.AppendLine(
                $"{functionName},{pointIndex}," +
                fitness.ToString("R", CultureInfo.InvariantCulture)
            );

            count++;
        }

        File.WriteAllText(
            outputPath,
            output.ToString(),
            Encoding.UTF8
        );

        Debug.Log(
            $"Validacao concluida! {count} pontos calculados."
        );

        Debug.Log("Resultado salvo em: " + outputPath);
    }

    private double EvaluateFunction(
        string functionName,
        double[] point
    )
    {
        return functionName switch
        {
            "Sphere" => Functions.SphereFunction(point),
            "Rastrigin" => Functions.RastriginFunction(point),
            "Ackley" => Functions.AckleyFunction(point),
            "Rosenbrock" => Functions.RosenbrockFunction(point),
            "Griewank" => Functions.GriewankFunction(point),
            "Himmelblau" => Functions.HimmelblauFunction(point),
            "Booth" => Functions.BoothFunction(point),
            "Beale" => Functions.BealeFunction(point),

            _ => throw new ArgumentException(
                "Funcao desconhecida: " + functionName
            )
        };
    }
}
