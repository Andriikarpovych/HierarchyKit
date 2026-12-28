```

BenchmarkDotNet v0.14.0, Windows 11 (10.0.26300.10251)
Unknown processor
.NET SDK 11.0.101
  [Host]   : .NET 10.0.16 (10.0.1626.57010), X64 RyuJIT AVX2
  ShortRun : .NET 10.0.16 (10.0.1626.57010), X64 RyuJIT AVX2

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | NodeCount | Shape | Mean            | Error            | StdDev         | Gen0     | Gen1     | Gen2     | Allocated  |
|--------------------- |---------- |------ |----------------:|-----------------:|---------------:|---------:|---------:|---------:|-----------:|
| **GetRootChildren**      | **100**       | **Deep**  |        **22.46 ns** |         **3.101 ns** |       **0.170 ns** |   **0.0102** |        **-** |        **-** |      **176 B** |
| TraverseFullSubtree  | 100       | Deep  |     3,357.63 ns |       343.548 ns |      18.831 ns |   0.6561 |        - |        - |    11336 B |
| TraverseWithMaxDepth | 100       | Deep  |       194.38 ns |        33.766 ns |       1.851 ns |   0.0360 |        - |        - |      624 B |
| **GetRootChildren**      | **100**       | **Wide**  |       **522.09 ns** |       **210.788 ns** |      **11.554 ns** |   **0.0782** |        **-** |        **-** |     **1352 B** |
| TraverseFullSubtree  | 100       | Wide  |     1,907.30 ns |       375.526 ns |      20.584 ns |   0.1869 |        - |        - |     3248 B |
| TraverseWithMaxDepth | 100       | Wide  |     2,093.76 ns |     2,219.659 ns |     121.667 ns |   0.1831 |        - |        - |     3176 B |
| **GetRootChildren**      | **1000**      | **Deep**  |        **31.12 ns** |       **185.850 ns** |      **10.187 ns** |   **0.0102** |        **-** |        **-** |      **176 B** |
| TraverseFullSubtree  | 1000      | Deep  |    25,891.58 ns |    28,785.116 ns |   1,577.809 ns |   6.5002 |        - |        - |   112138 B |
| TraverseWithMaxDepth | 1000      | Deep  |       128.04 ns |        19.058 ns |       1.045 ns |   0.0360 |        - |        - |      624 B |
| **GetRootChildren**      | **1000**      | **Wide**  |     **2,820.48 ns** |       **582.670 ns** |      **31.938 ns** |   **0.7019** |   **0.0076** |        **-** |    **12152 B** |
| TraverseFullSubtree  | 1000      | Wide  |    10,149.51 ns |     1,407.928 ns |      77.173 ns |   1.4343 |   0.0916 |        - |    24856 B |
| TraverseWithMaxDepth | 1000      | Wide  |     9,820.68 ns |     1,736.087 ns |      95.161 ns |   1.4343 |   0.0610 |        - |    24784 B |
| **GetRootChildren**      | **5000**      | **Deep**  |        **24.24 ns** |         **3.428 ns** |       **0.188 ns** |   **0.0102** |        **-** |        **-** |      **176 B** |
| TraverseFullSubtree  | 5000      | Deep  |   127,551.08 ns |    41,219.752 ns |   2,259.394 ns |  32.2266 |        - |        - |   560144 B |
| TraverseWithMaxDepth | 5000      | Deep  |       124.82 ns |         3.823 ns |       0.210 ns |   0.0360 |        - |        - |      624 B |
| **GetRootChildren**      | **5000**      | **Wide**  |    **13,148.93 ns** |     **1,683.314 ns** |      **92.268 ns** |   **3.4637** |   **0.1221** |        **-** |    **60152 B** |
| TraverseFullSubtree  | 5000      | Wide  |    49,548.59 ns |    11,317.481 ns |     620.349 ns |   9.8877 |   2.4414 |        - |   171618 B |
| TraverseWithMaxDepth | 5000      | Wide  |    52,554.26 ns |     5,658.703 ns |     310.173 ns |   9.8877 |   1.9531 |        - |   171546 B |
| **GetRootChildren**      | **10000**     | **Deep**  |        **25.43 ns** |         **4.724 ns** |       **0.259 ns** |   **0.0102** |        **-** |        **-** |      **176 B** |
| TraverseFullSubtree  | 10000     | Deep  |   255,772.25 ns |    48,445.203 ns |   2,655.445 ns |  64.4531 |        - |        - |  1120152 B |
| TraverseWithMaxDepth | 10000     | Deep  |       130.06 ns |        24.094 ns |       1.321 ns |   0.0360 |        - |        - |      624 B |
| **GetRootChildren**      | **10000**     | **Wide**  |    **26,510.50 ns** |     **7,193.942 ns** |     **394.324 ns** |   **6.9275** |        **-** |        **-** |   **120152 B** |
| TraverseFullSubtree  | 10000     | Wide  |   122,274.87 ns |     6,583.899 ns |     360.886 ns |  41.5039 |  41.5039 |  41.5039 |   342736 B |
| TraverseWithMaxDepth | 10000     | Wide  |   128,745.86 ns |     5,354.151 ns |     293.479 ns |  41.5039 |  41.5039 |  41.5039 |   342664 B |
| **GetRootChildren**      | **100000**    | **Deep**  |        **22.17 ns** |         **4.951 ns** |       **0.271 ns** |   **0.0102** |        **-** |        **-** |      **176 B** |
| TraverseFullSubtree  | 100000    | Deep  | 2,898,113.41 ns | 4,269,910.434 ns | 234,048.200 ns | 648.4375 |        - |        - | 11200292 B |
| TraverseWithMaxDepth | 100000    | Deep  |       126.28 ns |        28.239 ns |       1.548 ns |   0.0360 |        - |        - |      624 B |
| **GetRootChildren**      | **100000**    | **Wide**  |   **402,378.96 ns** |    **19,800.054 ns** |   **1,085.308 ns** | **104.0039** | **104.0039** | **104.0039** |  **1200690 B** |
| TraverseFullSubtree  | 100000    | Wide  | 1,189,319.92 ns |   160,298.259 ns |   8,786.489 ns | 285.1563 | 277.3438 | 277.3438 |  2899024 B |
| TraverseWithMaxDepth | 100000    | Wide  | 1,360,221.35 ns |   102,944.182 ns |   5,642.718 ns | 287.1094 | 279.2969 | 279.2969 |  2898954 B |
