using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class SystemValidationBenchmark : MonoBehaviour
{
    [Header("Executar ao iniciar (Play)")]
    public bool runOnStart = true;

    void Start()
    {
        if (runOnStart)
        {
            RunAllParserTests();
        }
    }

    [ContextMenu("Executar Testes do Parser")]
    public void RunAllParserTests()
    {
        string path = Path.Combine(Application.persistentDataPath, "parser_validation_results.csv");
        StringBuilder sb = new StringBuilder();

        
        // PARTE A: SUÍTE DE TESTES FUNCIONAIS (CAIXA-PRETA)
        sb.AppendLine("=== PARTE A: VALIDACAO FUNCIONAL DO PARSER ===");
        sb.AppendLine("ID,Categoria,Expressao,Dimensao,ValidacaoEsperada,ValidacaoObtida,ValorObtido,Status");

        var testCases = new List<(string id, string cat, string expr, int dim, bool expectedValid)>
        {
            ("TC01", "Precedencia", "2 + 3 * x0^2 - x1 / 2", 2, true),
            ("TC02", "Associatividade Potencia", "x0^2^3", 1, true),
            ("TC03", "Trigonometria Aninhada", "sin(sqrt(x0^2 + x1^2)) + cos(x0 * x1)", 2, true),
            ("TC04", "Exponencial e Log", "exp(-0.5 * (x0^2 + x1^2)) + ln(abs(x0) + 1) + log(100, 10)", 2, true),
            ("TC05", "Constantes e Min/Max", "pi * x0 + e * x1 + min(x0, x1) + max(x0, x1)", 2, true),
            ("TC06", "Multidimensional (5D)", "x0^2 + x1^2 + x2^2 + x3^2 + x4^2", 5, true),
            ("TC07", "Divisao por Zero", "1 / (x0 - x0)", 1, true), // Valida sintaxe, mas retorna Infinity na avaliacao
            ("TC08", "Dominio Invalido (Sqrt Neg)", "sqrt(-abs(x0) - 1)", 1, true), // Retorna Infinity (NaN tratado)
            ("TC09", "Expressao Vazia", "   ", 2, false),
            ("TC10", "Indices Nao Sequenciais", "x0^2 + x2^2", 3, false),
            ("TC11", "Dimensao Incompativel", "x0^2 + x1^2 + x2^2", 2, false),
            ("TC12", "Parenteses Desbalanceados", "sin(x0 + (x1 * 2)", 2, false),
            ("TC13", "Sintaxe Incompleta", "x0 + * x1", 2, false),
            ("TC14", "Funcao Desconhecida", "seno(x0) + x1", 2, false),
            ("TC15", "Caractere Invalido / Injecao", "x0^2; System.Environment.Exit(0);", 2, false)
        };

        double[] samplePoint = new double[] { 2.0, 3.0, 1.0, 0.5, -1.0 };

        foreach (var tc in testCases)
        {
            bool isValid = MathParser.ValidateExpression(tc.expr, tc.dim, out string err);
            double evalResult = double.NaN;

            if (isValid)
            {
                double[] pt = new double[tc.dim];
                Array.Copy(samplePoint, pt, tc.dim);
                evalResult = MathParser.EvaluateExpression(tc.expr, pt);
            }

            bool passed = (isValid == tc.expectedValid);
            string valStr = isValid ? evalResult.ToString("G6", CultureInfo.InvariantCulture) : $"Erro: {err}";

            sb.AppendLine($"{tc.id},{tc.cat},\"{tc.expr}\",{tc.dim},{tc.expectedValid},{isValid},\"{valStr}\",{(passed ? "PASSOU" : "FALHOU")}");
        }

        
        // PARTE B: BENCHMARK DE EQUIVALENCIA NUMERICA E OVERHEAD (10.000 PONTOS)
        sb.AppendLine();
        sb.AppendLine("=== PARTE B: BENCHMARK NATIVO VS PARSER (10.000 AVALIACOES) ===");
        sb.AppendLine("Funcao,ErroAbsolutoMaximo,TempoNativoMs,TempoParserMs,FatorOverhead");

        var benchmarks = new List<(string name, Func<double[], double> nativeFunc, string formula)>
        {
            ("Sphere", Functions.SphereFunction, "x0^2 + x1^2"),
            ("Rastrigin", Functions.RastriginFunction, "20 + (x0^2 - 10*cos(2*pi*x0)) + (x1^2 - 10*cos(2*pi*x1))"),
            ("Ackley", Functions.AckleyFunction, "-20*exp(-0.2*sqrt(0.5*(x0^2 + x1^2))) - exp(0.5*(cos(2*pi*x0) + cos(2*pi*x1))) + 20 + e"),
            ("Rosenbrock", Functions.RosenbrockFunction, "100*(x1 - x0^2)^2 + (1 - x0)^2"),
            ("Griewank", Functions.GriewankFunction, "(x0^2 + x1^2)/4000 - cos(x0)*cos(x1/sqrt(2)) + 1"),
            ("Himmelblau", Functions.HimmelblauFunction, "((x0^2 + x1 - 11)^2 + (x0 + x1^2 - 7)^2)*0.01"),
            ("Booth", Functions.BoothFunction, "((x0 + 2*x1 - 7)^2 + (2*x0 + x1 - 5)^2)*0.05"),
            ("Beale", Functions.BealeFunction, "((1.5 - x0 + x0*x1)^2 + (2.25 - x0 + x0*x1^2)^2 + (2.625 - x0 + x0*x1^3)^2)*0.1")
        };

        // Gera grade 100x100 = 10.000 pontos (simulando a geracao da malha 3D)
        int gridSize = 100;
        List<double[]> gridPoints = new List<double[]>(gridSize * gridSize);
        for (int i = 0; i < gridSize; i++)
        {
            for (int j = 0; j < gridSize; j++)
            {
                double x = -4.0 + (8.0 * i / (gridSize - 1));
                double y = -4.0 + (8.0 * j / (gridSize - 1));
                gridPoints.Add(new double[] { x, y });
            }
        }

        // Aquecimento (JIT)
        Functions.SphereFunction(gridPoints[0]);
        MathParser.EvaluateExpression("x0^2 + x1^2", gridPoints[0]);

        foreach (var bm in benchmarks)
        {
            double maxAbsError = 0.0;

            // Mede tempo nativo
            Stopwatch swNative = Stopwatch.StartNew();
            double[] nativeResults = new double[gridPoints.Count];
            for (int k = 0; k < gridPoints.Count; k++)
            {
                nativeResults[k] = bm.nativeFunc(gridPoints[k]);
            }
            swNative.Stop();

            // Mede tempo do parser
            Stopwatch swParser = Stopwatch.StartNew();
            for (int k = 0; k < gridPoints.Count; k++)
            {
                double parsedVal = MathParser.EvaluateExpression(bm.formula, gridPoints[k]);
                double diff = Math.Abs(nativeResults[k] - parsedVal);
                if (diff > maxAbsError) maxAbsError = diff;
            }
            swParser.Stop();

            double tNative = swNative.Elapsed.TotalMilliseconds;
            double tParser = swParser.Elapsed.TotalMilliseconds;
            double overhead = tNative > 0 ? (tParser / tNative) : 0.0;

            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "{0},{1:E2},{2:F3},{3:F3},{4:F1}x",
                bm.name, maxAbsError, tNative, tParser, overhead));
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        Debug.Log($"✅ Benchmark do Parser concluído! Resultados salvos em: {path}");
    }
}
