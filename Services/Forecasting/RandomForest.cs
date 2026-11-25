namespace Investment_Tracker.Services.Forecasting
{

    /// Arbore de decizie pentru regresie, scris de la zero.
    ///
    /// Construirea: la fiecare nod se cauta impartirea "caracteristica j <= prag"
    /// care micsoreaza cel mai mult suma patratelor erorilor (SSE) din cele doua parti.
    /// O frunza intoarce media tintelor exemplelor care au ajuns in ea.
    public sealed class RegressionTree
    {
        private sealed class Node
        {
            public int Feature = -1;          // -1 = frunza
            public double Threshold;
            public double Value;              // media tintelor (folosita in frunze)
            public Node? Left, Right;
        }

        private readonly int _maxDepth;
        private readonly int _minLeaf;
        private readonly int _featuresPerSplit;
        private readonly Random _rng;
        private Node _root = new();

        public RegressionTree(int maxDepth, int minLeaf, int featuresPerSplit, Random rng)
        {
            _maxDepth = maxDepth;
            _minLeaf = minLeaf;
            _featuresPerSplit = featuresPerSplit;
            _rng = rng;
        }

        public void Fit(double[][] x, double[] y, int[] rows) => _root = Build(x, y, rows, depth: 0);

        public double Predict(double[] features)
        {
            var node = _root;
            while (node.Feature >= 0)
                node = features[node.Feature] <= node.Threshold ? node.Left! : node.Right!;
            return node.Value;
        }

        private Node Build(double[][] x, double[] y, int[] rows, int depth)
        {
            var node = new Node { Value = rows.Average(r => y[r]) };

            // Oprire: adancime maxima sau prea putine exemple ca sa obtinem doua frunze valide
            if (depth >= _maxDepth || rows.Length < 2 * _minLeaf)
                return node;

            var totalSum = rows.Sum(r => y[r]);
            var totalSq = rows.Sum(r => y[r] * y[r]);
            var parentSse = totalSq - totalSum * totalSum / rows.Length;

            double bestSse = parentSse;
            int bestFeature = -1;
            double bestThreshold = 0;

            // Random Forest: fiecare nod incearca doar cateva caracteristici, alese aleator
            foreach (var j in RandomFeatures(x[0].Length))
            {
                var sorted = rows.OrderBy(r => x[r][j]).ToArray();

                double leftSum = 0, leftSq = 0;
                for (var i = 0; i < sorted.Length - 1; i++)
                {
                    var yi = y[sorted[i]];
                    leftSum += yi;
                    leftSq += yi * yi;

                    var leftCount = i + 1;
                    var rightCount = sorted.Length - leftCount;
                    if (leftCount < _minLeaf || rightCount < _minLeaf) continue;

                    var current = x[sorted[i]][j];
                    var next = x[sorted[i + 1]][j];
                    if (current == next) continue;   // nu putem separa valori egale

                    // SSE = sum(y^2) - (sum y)^2 / n, calculat pentru ambele parti
                    var rightSum = totalSum - leftSum;
                    var rightSq = totalSq - leftSq;
                    var sse = (leftSq - leftSum * leftSum / leftCount)
                            + (rightSq - rightSum * rightSum / rightCount);

                    if (sse < bestSse - 1e-12)
                    {
                        bestSse = sse;
                        bestFeature = j;
                        bestThreshold = (current + next) / 2;
                    }
                }
            }

            if (bestFeature < 0)
                return node;   // nicio impartire nu reduce eroarea -> frunza

            node.Feature = bestFeature;
            node.Threshold = bestThreshold;
            node.Left = Build(x, y, rows.Where(r => x[r][bestFeature] <= bestThreshold).ToArray(), depth + 1);
            node.Right = Build(x, y, rows.Where(r => x[r][bestFeature] > bestThreshold).ToArray(), depth + 1);
            return node;
        }

        private IEnumerable<int> RandomFeatures(int count) =>
            Enumerable.Range(0, count).OrderBy(_ => _rng.Next()).Take(Math.Min(_featuresPerSplit, count));
    }

    /// Random Forest pentru regresie: multi arbori, fiecare antrenat pe un esantion
    /// bootstrap (randuri alese aleator, cu repetare), iar predictia = media arborilor.
    public sealed class RandomForestRegressor
    {
        private readonly int _trees;
        private readonly int _maxDepth;
        private readonly int _minLeaf;
        private readonly int _featuresPerSplit;
        private readonly Random _rng;
        private readonly List<RegressionTree> _forest = new();

        public RandomForestRegressor(int trees, int maxDepth, int minLeaf, int featuresPerSplit, int seed)
        {
            _trees = trees;
            _maxDepth = maxDepth;
            _minLeaf = minLeaf;
            _featuresPerSplit = featuresPerSplit;
            _rng = new Random(seed);   // seed fix -> rezultate reproductibile
        }

        public void Fit(double[][] x, double[] y)
        {
            _forest.Clear();
            var n = x.Length;

            for (var t = 0; t < _trees; t++)
            {
                // Bootstrap: n randuri alese aleator, cu repetare
                var rows = new int[n];
                for (var i = 0; i < n; i++)
                    rows[i] = _rng.Next(n);

                var tree = new RegressionTree(_maxDepth, _minLeaf, _featuresPerSplit, _rng);
                tree.Fit(x, y, rows);
                _forest.Add(tree);
            }
        }

        public double Predict(double[] features) => _forest.Average(t => t.Predict(features));
    }
}
