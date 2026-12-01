using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    /// <summary>
    /// Manages the hex-packed bubble grid, nearest-cell snapping, flood-fill matching,
    /// floating-cluster detection, smooth row slide-in, and Rush Mode spawning.
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        [SerializeField] private GameConfig config;
        [SerializeField] private Bubble bubblePrefab;
        [SerializeField] private Transform gridContainer;
        [SerializeField] private Sprite[] colorBlindSymbols; // 6 symbols matching BubbleColor enum
        [SerializeField] private Sprite bombSprite;
        [SerializeField] private Sprite rainbowSprite;
        [SerializeField] private Sprite lightningSprite;
        [SerializeField] private Sprite captureSprite;
        [SerializeField] private Sprite splashSprite;
        [SerializeField] private Sprite freezeSprite;
        [SerializeField] private Sprite stoneSprite;
        [SerializeField] private Sprite lockedSprite;
        [SerializeField] private Sprite movingSprite;
        [SerializeField] private Sprite bombTrapSprite;

        private readonly List<Bubble[]> rows = new List<Bubble[]>();
        private int parityOffset;
        private int dropCounter;
        private float rowHeight;
        private float leftMarginX;
        private Coroutine slideCoroutine;
        private LevelConfig activeLevel;

        public bool ColorBlindMode { get; private set; }
        public float CurrentDangerLineY => activeLevel != null ? activeLevel.dangerLineY : config.dangerLineY;
        public int ParityOffset => parityOffset;
        public int DropCounter => dropCounter;

        private void Awake()
        {
            rowHeight = config.bubbleRadius * Mathf.Sqrt(3f);
            float totalWidth = config.cols * config.bubbleRadius * 2f;
            leftMarginX = -totalWidth * 0.5f + config.bubbleRadius;
        }

        public bool IsOddRow(int row) => ((row + parityOffset) % 2) == 1;
        public int ColsInRow(int row) => IsOddRow(row) ? config.cols - 1 : config.cols;
        public float RowHeight => rowHeight;

        public Vector3 CellToWorld(int row, int col)
        {
            float xOffset = IsOddRow(row) ? config.bubbleRadius : 0f;
            float x = leftMarginX + col * config.bubbleRadius * 2f + xOffset;
            float y = config.topY - config.bubbleRadius - row * rowHeight;
            return new Vector3(x, y, 0f);
        }

        public Bubble Get(int row, int col)
        {
            if (row < 0 || row >= rows.Count) return null;
            if (col < 0 || col >= rows[row].Length) return null;
            return rows[row][col];
        }

        public void Set(int row, int col, Bubble bubble)
        {
            while (rows.Count <= row)
            {
                rows.Add(new Bubble[ColsInRow(rows.Count)]);
            }

            if (col >= 0 && col < rows[row].Length)
            {
                rows[row][col] = bubble;
                if (bubble != null)
                {
                    bubble.Row = row;
                    bubble.Col = col;
                    bubble.transform.SetParent(gridContainer, true);
                    bubble.SetGridWorldPos(CellToWorld(row, col));
                    bubble.SetColliderEnabled(true);
                }
            }
        }

        public void ClearBoard()
        {
            if (slideCoroutine != null)
            {
                StopCoroutine(slideCoroutine);
                slideCoroutine = null;
            }

            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != null)
                    {
                        Destroy(rows[r][c].gameObject);
                    }
                }
            }
            rows.Clear();
            parityOffset = 0;
            dropCounter = 0;
        }

        public void InitFromLevel(LevelConfig level)
        {
            activeLevel = level;
            ClearBoard();
            if (level == null)
            {
                InitBoard(config.initialRows, config.initialColors);
                return;
            }

            CellSpec[,] layout = RowPatternGenerator.GenerateStartingBoard(level, config.cols, parityOffset);
            int numRows = layout.GetLength(0);

            for (int r = 0; r < numRows; r++)
            {
                int cols = ColsInRow(r);
                Bubble[] rowArr = new Bubble[cols];
                for (int c = 0; c < cols; c++)
                {
                    CellSpec spec = layout[r, c];
                    if (!spec.occupied) continue;

                    Bubble b = SpawnBubbleInstance(spec.color, spec.power, spec.obstacle);
                    rowArr[c] = b;
                    b.Row = r;
                    b.Col = c;
                    b.SetGridWorldPos(CellToWorld(r, c));
                }
                rows.Add(rowArr);
            }
        }

        public void InitBoard(int numRows, int numColors)
        {
            activeLevel = null;
            ClearBoard();
            for (int r = 0; r < numRows; r++)
            {
                int cols = ColsInRow(r);
                Bubble[] rowArr = new Bubble[cols];
                for (int c = 0; c < cols; c++)
                {
                    if (r == numRows - 1 && Random.value < 0.15f) continue;
                    Bubble b = CreateRandomBubble(numColors, true);
                    rowArr[c] = b;
                    b.Row = r;
                    b.Col = c;
                    b.transform.position = CellToWorld(r, c);
                }
                rows.Add(rowArr);
            }
        }

        public Bubble CreateRandomBubble(int numColors, bool allowPower)
        {
            PowerType power = PowerType.None;
            if (allowPower && Random.value < config.powerUpSpawnChance)
            {
                power = (PowerType)Random.Range(1, 7);
            }

            BubbleColor color = (BubbleColor)Random.Range(0, Mathf.Clamp(numColors, 1, config.maxColors));
            return SpawnBubbleInstance(color, power);
        }

        public Bubble SpawnBubbleInstance(BubbleColor color, PowerType power, ObstacleType obstacle = ObstacleType.None)
        {
            Bubble b = Instantiate(bubblePrefab, gridContainer);
            Sprite sym = GetSymbolFor(color, power, obstacle);
            float grav = activeLevel != null ? activeLevel.bubbleFallGravity : 18f;
            b.Initialize(color, power, config.GetColor(color), sym, ColorBlindMode, obstacle, grav);
            return b;
        }

        public Sprite GetSymbolFor(BubbleColor color, PowerType power, ObstacleType obstacle = ObstacleType.None)
        {
            if (obstacle == ObstacleType.Stone) return stoneSprite;
            if (obstacle == ObstacleType.Locked) return lockedSprite;
            if (obstacle == ObstacleType.Moving) return movingSprite;
            if (obstacle == ObstacleType.BombTrap) return bombTrapSprite;
            if (power == PowerType.Bomb) return bombSprite;
            if (power == PowerType.Rainbow) return rainbowSprite;
            if (power == PowerType.Lightning) return lightningSprite;
            if (power == PowerType.Capture) return captureSprite;
            if (power == PowerType.Splash) return splashSprite;
            if (power == PowerType.Freeze) return freezeSprite;
            int idx = (int)color;
            if (colorBlindSymbols != null && idx >= 0 && idx < colorBlindSymbols.Length)
            {
                return colorBlindSymbols[idx];
            }
            return null;
        }

        public void SetColorBlindMode(bool enabled)
        {
            ColorBlindMode = enabled;
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    Bubble b = rows[r][c];
                    if (b != null) b.UpdateSymbol(GetSymbolFor(b.ColorType, b.Power, b.Obstacle), enabled);
                }
            }
        }

        public List<Vector2Int> GetAllOccupiedCells()
        {
            List<Vector2Int> list = new List<Vector2Int>();
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != null) list.Add(new Vector2Int(r, c));
                }
            }
            return list;
        }

        public void SetFrozen(bool frozen)
        {
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != null) rows[r][c].IsFrozen = frozen;
                }
            }
        }

        public List<BubbleSnapshot> ExportSnapshots()
        {
            List<BubbleSnapshot> list = new List<BubbleSnapshot>();
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    Bubble b = rows[r][c];
                    if (b == null) continue;
                    list.Add(new BubbleSnapshot
                    {
                        row = r,
                        col = c,
                        color = b.ColorType,
                        power = b.Power,
                        obstacle = b.Obstacle,
                        hitPoints = b.HitPoints,
                        movePhase = b.MovePhase
                    });
                }
            }
            return list;
        }

        public void RestoreFromSnapshots(List<BubbleSnapshot> snaps, int savedParity, int savedDropCounter, float animDuration)
        {
            ClearBoard();
            parityOffset = savedParity;
            dropCounter = savedDropCounter;

            if (snaps == null) return;
            foreach (BubbleSnapshot s in snaps)
            {
                Bubble b = SpawnBubbleInstance(s.color, s.power, s.obstacle);
                Set(s.row, s.col, b);
                b.RestoreDurability(s.hitPoints, new Color(0.28f, 0.30f, 0.34f));
                b.MovePhase = s.movePhase;
                Vector3 target = CellToWorld(s.row, s.col);
                b.PlayUndoReturnAnimation(target + Vector3.down * 0.45f, target, animDuration);
            }
            TrimEmptyRows();
        }

        public List<Vector2Int> GetNeighbors(int row, int col)
        {
            bool isOdd = IsOddRow(row);
            int[,] offsets = isOdd
                ? new int[,] { { 0, -1 }, { 0, 1 }, { -1, 0 }, { -1, 1 }, { 1, 0 }, { 1, 1 } }
                : new int[,] { { 0, -1 }, { 0, 1 }, { -1, -1 }, { -1, 0 }, { 1, -1 }, { 1, 0 } };

            List<Vector2Int> list = new List<Vector2Int>(6);
            for (int i = 0; i < 6; i++)
            {
                int nr = row + offsets[i, 0];
                int nc = col + offsets[i, 1];
                if (nr >= 0 && nc >= 0 && nc < ColsInRow(nr))
                {
                    list.Add(new Vector2Int(nr, nc));
                }
            }
            return list;
        }

        public Vector2Int FindNearestEmptyCell(Vector3 worldPos)
        {
            int approxRow = Mathf.Max(0, Mathf.RoundToInt((config.topY - config.bubbleRadius - worldPos.y) / rowHeight));
            Vector2Int best = new Vector2Int(approxRow, 0);
            float bestDistSq = float.MaxValue;

            int minRow = Mathf.Max(0, approxRow - 2);
            int maxRow = approxRow + 2;

            for (int r = minRow; r <= maxRow; r++)
            {
                int cols = ColsInRow(r);
                for (int c = 0; c < cols; c++)
                {
                    if (Get(r, c) != null) continue;
                    Vector3 cellPos = CellToWorld(r, c);
                    float dSq = (cellPos - worldPos).sqrMagnitude;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        best = new Vector2Int(r, c);
                    }
                }
            }
            return best;
        }

        public List<Vector2Int> FindColorCluster(int startRow, int startCol, BubbleColor targetColor)
        {
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            List<Vector2Int> cluster = new List<Vector2Int>();

            Vector2Int start = new Vector2Int(startRow, startCol);
            visited.Add(start);
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                Vector2Int curr = queue.Dequeue();
                Bubble b = Get(curr.x, curr.y);
                if (b == null) continue;

                bool matches = b.Power == PowerType.Rainbow ||
                               (b.Power == PowerType.None &&
                                b.Obstacle != ObstacleType.Stone &&
                                b.Obstacle != ObstacleType.Locked &&
                                b.ColorType == targetColor);
                if (!matches) continue;

                cluster.Add(curr);
                foreach (Vector2Int n in GetNeighbors(curr.x, curr.y))
                {
                    if (!visited.Contains(n))
                    {
                        visited.Add(n);
                        queue.Enqueue(n);
                    }
                }
            }
            return cluster;
        }

        public List<Bubble> FindFloatingBubbles()
        {
            List<Bubble> floating = new List<Bubble>();
            if (rows.Count == 0) return floating;

            HashSet<Vector2Int> anchored = new HashSet<Vector2Int>();
            Queue<Vector2Int> queue = new Queue<Vector2Int>();

            for (int c = 0; c < rows[0].Length; c++)
            {
                if (rows[0][c] != null)
                {
                    Vector2Int cell = new Vector2Int(0, c);
                    anchored.Add(cell);
                    queue.Enqueue(cell);
                }
            }

            while (queue.Count > 0)
            {
                Vector2Int curr = queue.Dequeue();
                foreach (Vector2Int n in GetNeighbors(curr.x, curr.y))
                {
                    if (!anchored.Contains(n) && Get(n.x, n.y) != null)
                    {
                        anchored.Add(n);
                        queue.Enqueue(n);
                    }
                }
            }

            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != null && !anchored.Contains(new Vector2Int(r, c)))
                    {
                        floating.Add(rows[r][c]);
                        rows[r][c] = null;
                    }
                }
            }
            return floating;
        }

        public void CollectBombTargets(int centerRow, int centerCol, HashSet<Vector2Int> toPop)
        {
            Vector3 center = CellToWorld(centerRow, centerCol);
            float radiusSq = Mathf.Pow(config.bubbleRadius * 4.4f, 2f);

            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] == null) continue;
                    if ((CellToWorld(r, c) - center).sqrMagnitude <= radiusSq)
                    {
                        toPop.Add(new Vector2Int(r, c));
                    }
                }
            }
        }

        public void CollectLightningTargets(int targetRow, HashSet<Vector2Int> toPop)
        {
            if (targetRow < 0 || targetRow >= rows.Count) return;
            for (int c = 0; c < rows[targetRow].Length; c++)
            {
                if (rows[targetRow][c] != null)
                {
                    toPop.Add(new Vector2Int(targetRow, c));
                }
            }
        }

        public Bubble RemoveAt(int row, int col)
        {
            Bubble b = Get(row, col);
            if (b != null) rows[row][col] = null;
            return b;
        }

        public void TrimEmptyRows()
        {
            while (rows.Count > 0)
            {
                bool any = false;
                for (int c = 0; c < rows[rows.Count - 1].Length; c++)
                {
                    if (rows[rows.Count - 1][c] != null)
                    {
                        any = true;
                        break;
                    }
                }
                if (any) break;
                rows.RemoveAt(rows.Count - 1);
            }
        }

        public List<BubbleColor> GetActiveColors()
        {
            HashSet<BubbleColor> set = new HashSet<BubbleColor>();
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    Bubble b = rows[r][c];
                    if (b != null && b.Power == PowerType.None)
                    {
                        set.Add(b.ColorType);
                    }
                }
            }
            return new List<BubbleColor>(set);
        }

        public bool IsEmpty() => GetOccupiedRowCount() == 0;

        public int GetOccupiedRowCount()
        {
            int count = 0;
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != null)
                    {
                        count++;
                        break;
                    }
                }
            }
            return count;
        }

        public float GetLowestBubbleBottomY()
        {
            float minY = float.MaxValue;
            bool found = false;
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != null)
                    {
                        found = true;
                        float bottom = CellToWorld(r, c).y - config.bubbleRadius;
                        if (bottom < minY) minY = bottom;
                    }
                }
            }
            return found ? minY : float.MaxValue;
        }

        public bool HasReachedDangerLine() => GetLowestBubbleBottomY() <= CurrentDangerLineY;

        public void InsertTopRow(int numColors)
        {
            dropCounter++;
            parityOffset = (parityOffset + 1) % 2;
            int cols = ColsInRow(0);
            Bubble[] newRow = new Bubble[cols];

            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != null) rows[r][c].Row = r + 1;
                }
            }

            if (activeLevel != null)
            {
                CellSpec[] patternRow = RowPatternGenerator.GenerateDropRow(activeLevel, cols, dropCounter);
                for (int c = 0; c < cols; c++)
                {
                    CellSpec spec = patternRow[c];
                    if (!spec.occupied) continue;
                    Bubble b = SpawnBubbleInstance(spec.color, spec.power, spec.obstacle);
                    newRow[c] = b;
                    b.Row = 0;
                    b.Col = c;
                    b.SetGridWorldPos(CellToWorld(0, c));
                }
            }
            else
            {
                List<BubbleColor> active = GetActiveColors();
                for (int c = 0; c < cols; c++)
                {
                    Bubble b;
                    if (Random.value < config.powerUpSpawnChance)
                    {
                        b = CreateRandomBubble(numColors, true);
                    }
                    else
                    {
                        BubbleColor chosen = (active.Count > 0 && Random.value < 0.75f)
                            ? active[Random.Range(0, active.Count)]
                            : (BubbleColor)Random.Range(0, numColors);
                        b = SpawnBubbleInstance(chosen, PowerType.None);
                    }
                    newRow[c] = b;
                    b.Row = 0;
                    b.Col = c;
                    b.SetGridWorldPos(CellToWorld(0, c));
                }
            }

            rows.Insert(0, newRow);
            AnimateRowsSlideIn();
        }

        public void SpawnRushBubbles(int count, int numColors)
        {
            if (rows.Count == 0) rows.Add(new Bubble[ColsInRow(0)]);

            for (int i = 0; i < count; i++)
            {
                List<int> emptyCols = new List<int>();
                for (int c = 0; c < rows[0].Length; c++)
                {
                    if (rows[0][c] == null) emptyCols.Add(c);
                }

                if (emptyCols.Count == 0)
                {
                    if (GetLowestBubbleBottomY() - rowHeight <= CurrentDangerLineY) break;

                    parityOffset = (parityOffset + 1) % 2;
                    for (int r = 0; r < rows.Count; r++)
                    {
                        for (int c = 0; c < rows[r].Length; c++)
                        {
                            if (rows[r][c] != null) rows[r][c].Row = r + 1;
                        }
                    }
                    rows.Insert(0, new Bubble[ColsInRow(0)]);
                    AnimateRowsSlideIn();
                    for (int c = 0; c < rows[0].Length; c++) emptyCols.Add(c);
                }

                int col = emptyCols[Random.Range(0, emptyCols.Count)];
                List<BubbleColor> active = GetActiveColors();
                BubbleColor chosen = (active.Count > 0 && Random.value < 0.7f)
                    ? active[Random.Range(0, active.Count)]
                    : (BubbleColor)Random.Range(0, numColors);

                Bubble b = SpawnBubbleInstance(chosen, PowerType.None);
                rows[0][col] = b;
                b.Row = 0;
                b.Col = col;
                b.transform.position = CellToWorld(0, col);
                b.PlaySpawnAnimation(config.bubbleSpawnAnimDuration);
            }
        }

        private void AnimateRowsSlideIn()
        {
            if (slideCoroutine != null) StopCoroutine(slideCoroutine);
            slideCoroutine = StartCoroutine(SlideRowsRoutine());
        }

        private IEnumerator SlideRowsRoutine()
        {
            float elapsed = 0f;
            float duration = activeLevel != null ? activeLevel.rowSlideDuration : config.rowSlideDuration;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float offset = Mathf.Lerp(rowHeight, 0f, 1f - Mathf.Pow(1f - t, 2f));

                for (int r = 0; r < rows.Count; r++)
                {
                    for (int c = 0; c < rows[r].Length; c++)
                    {
                        if (rows[r][c] != null)
                        {
                            rows[r][c].transform.position = CellToWorld(r, c) + Vector3.up * offset;
                        }
                    }
                }
                yield return null;
            }

            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != null) rows[r][c].SetGridWorldPos(CellToWorld(r, c));
                }
            }
            slideCoroutine = null;
        }
    }
}
