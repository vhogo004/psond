using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class MeshPerformanceBenchmark : MonoBehaviour
{
    [Header("Referência do PSO na Cena")]
    public PSO psoController;

    [Header("Executar ao iniciar (Play)")]
    public bool runOnStart = true;
    public Button startMeshButton;
    void Start()
    {
        if (runOnStart && psoController != null)
        {
            StartCoroutine(RunMeshBenchmarkRoutine());
        }
    }

    private IEnumerator RunMeshBenchmarkRoutine()
    {
        // Aguarda 1 segundo para a cena inicial estabilizar
        yield return new WaitForSeconds(1.0f);

        string path = Path.Combine(Application.persistentDataPath, "mesh_performance_results.csv");
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Dimensoes,ResolucaoGrade,TotalVertices,TotalTriangulos,TempoMalhaMs,AvgFPS,OnePercentLowFPS,PicoMemoriaMB");

        int[] dimensoesTeste = { 2, 30 };
        int[] resolucoesTeste = { 40, 80, 120, 180 };

        // Garante que V-Sync esteja desligado para medir FPS real
        QualitySettings.vSyncCount = 0;

        foreach (int dim in dimensoesTeste)
        {
            foreach (int res in resolucoesTeste)
            {
                // Ajusta a resolução diretamente no FunctionMesh
                psoController.scriptMesh.resolution = res;

                startMeshButton.onClick.Invoke();
                // Gera a malha e inicializa o PCA (se dim > 2) usando Rastrigin
                psoController.canUpdateMeshVisuals = true;
                psoController.StartOptimization(PSO.FunctionType.Rastrigin, dim, 0);

                float meshGenTimeMs = psoController.scriptMesh.LastMeshGenerationTimeMs;

                // Aguarda 1 frame para o Unity subir os novos vértices para a GPU
                yield return null;

                // Mede FPS, 1% Low FPS e Memória durante 60 frames de renderização contínua
                List<float> frameTimes = new List<float>(60);
                long peakMemBytes = 0;

                for (int f = 0; f < 60; f++)
                {
                    yield return null;
                    if (Time.unscaledDeltaTime > 0f)
                        frameTimes.Add(Time.unscaledDeltaTime);

                    long currentMem = Profiler.GetTotalAllocatedMemoryLong();
                    if (currentMem > peakMemBytes)
                        peakMemBytes = currentMem;
                }

                float sumDt = 0f;
                foreach (float dt in frameTimes) sumDt += dt;
                float avgFPS = frameTimes.Count / sumDt;

                frameTimes.Sort();
                int idx99 = Mathf.Clamp((int)(frameTimes.Count * 0.99f), 0, frameTimes.Count - 1);
                float onePercentLow = 1f / frameTimes[idx99];

                double peakMemMB = peakMemBytes / (1024.0 * 1024.0);
                int totalVertices = res * res;
                int totalTriangles = (res - 1) * (res - 1) * 2;

                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0},{1}x{1},{2},{3},{4:F2},{5:F1},{6:F1},{7:F2}",
                    dim, res, totalVertices, totalTriangles, meshGenTimeMs, avgFPS, onePercentLow, peakMemMB));

                Debug.Log($"[Malha D={dim}, Res={res}x{res}] TempoMalha: {meshGenTimeMs:F2}ms | FPS: {avgFPS:F1}");
            }
        }

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        Debug.Log($"✅ Benchmark da Malha concluído! Arquivo salvo em: {path}");
    }
}
