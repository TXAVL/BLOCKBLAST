using System.Collections;
using System.Collections.Generic;
using BlockBlast.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBlast.Unity
{
    public sealed class BoardView : MonoBehaviour
    {
        private const int ShardPoolSize = 24;

        private struct PooledShard
        {
            public GameObject Go;
            public RectTransform Rect;
            public Image Image;
            public Vector2 Velocity;
            public float Spin;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
            public bool Active;
        }

        private int _boardSize;
        private ProceduralSpriteFactory _sprites;
        private Font _font;
        private Image _frameImage;
        private RectTransform _gridContainer;
        private RectTransform _fxLayer;
        private Image[,] _cellImages;
        private Image[,] _gemImages;
        private RectTransform[,] _cellRects;
        private float _cellSpacing = 3f;
        private float _padding = 10f;
        private Coroutine _shakeRoutine;

        private readonly PooledShard[] _shards = new PooledShard[ShardPoolSize];
        private int _activeShardCount;

        private const float BurstDuration = 0.26f;
        private const float BurstStagger = 0.03f;
        private Image[,] _burstImages;
        private float[,] _burstAge;
        private Color _burstColor;
        private int _activeBurstCount;

        private GameObject _floatingScoreGo;
        private RectTransform _floatingScoreRt;
        private Text _floatingScoreText;
        private Vector2 _floatingScoreOrigin;
        private Color _floatingScoreColor;
        private float _floatingScoreElapsed;
        private bool _floatingScoreActive;

        public RectTransform GridContainer => _gridContainer;

        public void Initialize(int boardSize, ProceduralSpriteFactory sprites, Font font)
        {
            _boardSize = boardSize;
            _sprites = sprites;
            _font = font;
            _cellImages = new Image[boardSize, boardSize];
            _gemImages = new Image[boardSize, boardSize];
            _cellRects = new RectTransform[boardSize, boardSize];

            _frameImage = gameObject.AddComponent<Image>();
            _frameImage.sprite = sprites.RoundedPanelSprite;
            _frameImage.type = Image.Type.Sliced;
            _frameImage.color = BlockPalette.BoardFrame;
            _frameImage.raycastTarget = false;

            var gridGo = new GameObject("GridContainer", typeof(RectTransform));
            gridGo.transform.SetParent(transform, false);
            _gridContainer = gridGo.GetComponent<RectTransform>();
            _gridContainer.anchorMin = Vector2.zero;
            _gridContainer.anchorMax = Vector2.one;
            _gridContainer.offsetMin = new Vector2(_padding, _padding);
            _gridContainer.offsetMax = new Vector2(-_padding, -_padding);

            for (int r = 0; r < boardSize; r++)
            {
                for (int c = 0; c < boardSize; c++)
                {
                    var cellGo = new GameObject("Cell_" + r + "_" + c, typeof(RectTransform), typeof(Image));
                    cellGo.transform.SetParent(_gridContainer, false);

                    var rt = cellGo.GetComponent<RectTransform>();
                    var img = cellGo.GetComponent<Image>();
                    img.sprite = sprites.CellSprite;
                    img.color = BlockPalette.EmptyCell;
                    img.raycastTarget = false;

                    var gemGo = new GameObject("Gem_" + r + "_" + c, typeof(RectTransform), typeof(Image));
                    gemGo.transform.SetParent(cellGo.transform, false);
                    var gemRt = gemGo.GetComponent<RectTransform>();
                    gemRt.anchorMin = new Vector2(0.18f, 0.18f);
                    gemRt.anchorMax = new Vector2(0.82f, 0.82f);
                    gemRt.offsetMin = Vector2.zero;
                    gemRt.offsetMax = Vector2.zero;

                    var gemImg = gemGo.GetComponent<Image>();
                    gemImg.sprite = sprites.GemSprite;
                    gemImg.color = Color.white;
                    gemImg.raycastTarget = false;
                    gemImg.enabled = false;

                    _cellRects[r, c] = rt;
                    _cellImages[r, c] = img;
                    _gemImages[r, c] = gemImg;
                }
            }

            // Nested Canvas isolates FX mesh rebuilds from the 64 static board cells
            var fxGo = new GameObject("BoardFxLayer", typeof(RectTransform), typeof(Canvas));
            fxGo.transform.SetParent(_gridContainer, false);
            _fxLayer = fxGo.GetComponent<RectTransform>();
            _fxLayer.anchorMin = Vector2.zero;
            _fxLayer.anchorMax = Vector2.one;
            _fxLayer.offsetMin = Vector2.zero;
            _fxLayer.offsetMax = Vector2.zero;

            InitializeFxPools();
            LayoutCells();
        }

        private void InitializeFxPools()
        {
            _burstImages = new Image[_boardSize, _boardSize];
            _burstAge = new float[_boardSize, _boardSize];
            for (int r = 0; r < _boardSize; r++)
            {
                for (int c = 0; c < _boardSize; c++)
                {
                    var burstGo = new GameObject("Burst_" + r + "_" + c, typeof(RectTransform), typeof(Image));
                    burstGo.transform.SetParent(_fxLayer, false);
                    var burst = burstGo.GetComponent<Image>();
                    burst.sprite = _sprites.BlockTileSprite;
                    burst.raycastTarget = false;
                    burstGo.SetActive(false);
                    _burstImages[r, c] = burst;
                }
            }

            for (int i = 0; i < ShardPoolSize; i++)
            {
                var go = new GameObject("Shard_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_fxLayer, false);

                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);

                var img = go.GetComponent<Image>();
                img.sprite = _sprites.BlockTileSprite;
                img.raycastTarget = false;
                go.SetActive(false);

                _shards[i] = new PooledShard
                {
                    Go = go,
                    Rect = rt,
                    Image = img,
                    Active = false
                };
            }

            _floatingScoreGo = new GameObject("FloatingScore", typeof(RectTransform), typeof(Text));
            _floatingScoreGo.transform.SetParent(_fxLayer, false);
            _floatingScoreRt = _floatingScoreGo.GetComponent<RectTransform>();
            _floatingScoreRt.anchorMin = new Vector2(0.5f, 0.5f);
            _floatingScoreRt.anchorMax = new Vector2(0.5f, 0.5f);
            _floatingScoreRt.pivot = new Vector2(0.5f, 0.5f);
            _floatingScoreRt.sizeDelta = new Vector2(300f, 90f);

            _floatingScoreText = _floatingScoreGo.GetComponent<Text>();
            _floatingScoreText.font = _font;
            _floatingScoreText.fontSize = 54;
            _floatingScoreText.fontStyle = FontStyle.Bold;
            _floatingScoreText.alignment = TextAnchor.MiddleCenter;
            _floatingScoreText.raycastTarget = false;
            _floatingScoreGo.SetActive(false);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_activeBurstCount > 0)
            {
                UpdateLineBurst(dt);
            }

            if (_activeShardCount > 0)
            {
                for (int i = 0; i < ShardPoolSize; i++)
                {
                    if (!_shards[i].Active) continue;

                    _shards[i].Elapsed += dt;
                    float t = _shards[i].Elapsed / _shards[i].Duration;
                    if (t >= 1f)
                    {
                        _shards[i].Active = false;
                        _shards[i].Go.SetActive(false);
                        _activeShardCount--;
                        continue;
                    }

                    _shards[i].Velocity.y -= 1300f * dt;
                    _shards[i].Rect.anchoredPosition += _shards[i].Velocity * dt;
                    _shards[i].Rect.Rotate(0f, 0f, _shards[i].Spin * dt);
                    _shards[i].Rect.localScale = Vector3.one * (1f - t * 0.75f);

                    Color c = _shards[i].BaseColor;
                    c.a = 1f - t;
                    _shards[i].Image.color = c;
                }
            }

            if (_floatingScoreActive)
            {
                _floatingScoreElapsed += dt;
                float t = _floatingScoreElapsed / 0.72f;
                if (t >= 1f)
                {
                    _floatingScoreActive = false;
                    _floatingScoreGo.SetActive(false);
                }
                else
                {
                    _floatingScoreRt.anchoredPosition = _floatingScoreOrigin + new Vector2(0f, Mathf.Lerp(0f, 130f, t));
                    float scale = t < 0.2f
                        ? Mathf.Lerp(0.6f, 1.18f, t / 0.2f)
                        : Mathf.Lerp(1.18f, 0.95f, (t - 0.2f) / 0.8f);
                    _floatingScoreRt.localScale = Vector3.one * scale;

                    Color c = _floatingScoreColor;
                    c.a = t < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f);
                    _floatingScoreText.color = c;
                }
            }
        }

        public void ApplyTheme()
        {
            if (_frameImage != null)
            {
                _frameImage.color = BlockPalette.BoardFrame;
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_cellRects != null)
            {
                LayoutCells();
            }
        }

        public void LayoutCells()
        {
            if (_gridContainer == null || _boardSize <= 0) return;

            Rect rect = _gridContainer.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;

            float boardSpan = Mathf.Min(rect.width, rect.height);
            float cellSize = (boardSpan - _cellSpacing * (_boardSize - 1)) / _boardSize;
            float totalSize = cellSize * _boardSize + _cellSpacing * (_boardSize - 1);
            float startX = -totalSize * 0.5f + cellSize * 0.5f;
            float startY = totalSize * 0.5f - cellSize * 0.5f;

            for (int r = 0; r < _boardSize; r++)
            {
                for (int c = 0; c < _boardSize; c++)
                {
                    RectTransform rt = _cellRects[r, c];
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(cellSize, cellSize);
                    rt.anchoredPosition = new Vector2(
                        startX + c * (cellSize + _cellSpacing),
                        startY - r * (cellSize + _cellSpacing));
                }
            }
        }

        public float GetCellSizeInCanvasUnits()
        {
            if (_gridContainer == null || _boardSize <= 0) return 80f;

            Rect rect = _gridContainer.rect;
            float boardSpan = Mathf.Min(rect.width, rect.height);
            if (boardSpan <= 0f) return 80f;

            return (boardSpan - _cellSpacing * (_boardSize - 1)) / _boardSize;
        }

        public float CellSpacing => _cellSpacing;

        public bool TryGetAnchorCell(
            Vector2 pieceCenterScreenPos,
            BlockShape shape,
            Camera uiCamera,
            out int anchorRow,
            out int anchorCol)
        {
            anchorRow = -1;
            anchorCol = -1;

            if (_gridContainer == null || shape == null) return false;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _gridContainer,
                    pieceCenterScreenPos,
                    uiCamera,
                    out Vector2 localPoint))
            {
                return false;
            }

            Rect rect = _gridContainer.rect;
            float boardSpan = Mathf.Min(rect.width, rect.height);
            if (boardSpan <= 0f) return false;

            float cellSize = (boardSpan - _cellSpacing * (_boardSize - 1)) / _boardSize;
            float step = cellSize + _cellSpacing;
            float halfBoard = (cellSize * _boardSize + _cellSpacing * (_boardSize - 1)) * 0.5f;

            float topLeftX = localPoint.x - (shape.Width - 1) * 0.5f * step;
            float topLeftY = localPoint.y + (shape.Height - 1) * 0.5f * step;

            float colFloat = (topLeftX + halfBoard - cellSize * 0.5f) / step;
            float rowFloat = (halfBoard - cellSize * 0.5f - topLeftY) / step;

            anchorCol = Mathf.RoundToInt(colFloat);
            anchorRow = Mathf.RoundToInt(rowFloat);

            return anchorRow >= -shape.Height && anchorRow <= _boardSize &&
                   anchorCol >= -shape.Width && anchorCol <= _boardSize;
        }

        public void RenderBoard(BoardGrid board)
        {
            for (int r = 0; r < _boardSize; r++)
            {
                for (int c = 0; c < _boardSize; c++)
                {
                    int colorId = board.GetCell(r, c);
                    PaintCell(r, c, colorId > 0, BlockPalette.GetBlockColor(colorId));
                    _cellRects[r, c].localScale = Vector3.one;
                    _gemImages[r, c].enabled = board.HasGem(r, c);
                }
            }
        }

        public void RenderPreview(BoardGrid board, BlockShape shape, PlacementPreview preview)
        {
            RenderBoard(board);
            if (!preview.IsValid || shape == null) return;

            Color pieceColor = BlockPalette.GetBlockColor(shape.ColorId);
            Color ghostColor = pieceColor;
            ghostColor.a = 0.45f;

            for (int i = 0; i < preview.Cells.Count; i++)
            {
                GridPosition pos = preview.Cells[i];
                PaintCell(pos.Row, pos.Col, true, ghostColor);
            }

            // Lines about to clear turn into the dragged piece's color
            for (int i = 0; i < preview.LinesToClear.Rows.Count; i++)
            {
                for (int c = 0; c < _boardSize; c++)
                {
                    PaintCell(preview.LinesToClear.Rows[i], c, true, pieceColor);
                }
            }

            for (int i = 0; i < preview.LinesToClear.Cols.Count; i++)
            {
                for (int r = 0; r < _boardSize; r++)
                {
                    PaintCell(r, preview.LinesToClear.Cols[i], true, pieceColor);
                }
            }
        }

        private void PaintCell(int row, int col, bool filled, Color color)
        {
            Image img = _cellImages[row, col];
            Sprite sprite = filled ? _sprites.BlockTileSprite : _sprites.CellSprite;
            if (img.sprite != sprite) img.sprite = sprite;
            img.color = filled ? color : BlockPalette.EmptyCell;
        }

        // Cleared cells pop outward from the middle of the clear. Drawn on the FX layer so a
        // fast next placement is never overwritten by the animation.
        private void StartLineBurst(IReadOnlyList<GridPosition> cells, Color accent)
        {
            float midRow = 0f;
            float midCol = 0f;
            for (int i = 0; i < cells.Count; i++)
            {
                midRow += cells[i].Row;
                midCol += cells[i].Col;
            }
            midRow /= cells.Count;
            midCol /= cells.Count;

            _burstColor = accent;
            float size = GetCellSizeInCanvasUnits();

            for (int i = 0; i < cells.Count; i++)
            {
                int r = cells[i].Row;
                int c = cells[i].Col;
                Image burst = _burstImages[r, c];
                if (!burst.gameObject.activeSelf)
                {
                    burst.gameObject.SetActive(true);
                    _activeBurstCount++;
                }

                _burstAge[r, c] = -(Mathf.Abs(r - midRow) + Mathf.Abs(c - midCol)) * BurstStagger;

                RectTransform rt = burst.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = _cellRects[r, c].anchoredPosition;
                rt.localScale = Vector3.one;
                burst.color = accent;
            }
        }

        private void UpdateLineBurst(float dt)
        {
            for (int r = 0; r < _boardSize; r++)
            {
                for (int c = 0; c < _boardSize; c++)
                {
                    Image burst = _burstImages[r, c];
                    if (!burst.gameObject.activeSelf) continue;

                    _burstAge[r, c] += dt;
                    float t = _burstAge[r, c] / BurstDuration;
                    if (t < 0f) continue;

                    if (t >= 1f)
                    {
                        burst.gameObject.SetActive(false);
                        _activeBurstCount--;
                        continue;
                    }

                    float scale = t < 0.3f ? Mathf.Lerp(1f, 1.2f, t / 0.3f) : Mathf.Lerp(1.2f, 0f, (t - 0.3f) / 0.7f);
                    burst.rectTransform.localScale = Vector3.one * scale;
                    burst.color = Color.Lerp(_burstColor, BlockPalette.ClearHighlight, 1f - t);
                }
            }
        }

        public void PlayPlacementFeedback(
            IReadOnlyList<GridPosition> placedCells,
            IReadOnlyList<GridPosition> clearedCells,
            Color burstAccent,
            int scoreAdded,
            int shakeLevel)
        {
            if (placedCells != null && placedCells.Count > 0)
            {
                StartCoroutine(PulseCellsCoroutine(placedCells, 1.14f, 0.12f));
            }

            if (clearedCells != null && clearedCells.Count > 0)
            {
                StartLineBurst(clearedCells, burstAccent);
                SpawnPooledShatterBurst(clearedCells, burstAccent);

                if (scoreAdded > 0)
                {
                    Vector2 avgPos = Vector2.zero;
                    for (int i = 0; i < clearedCells.Count; i++)
                    {
                        avgPos += _cellRects[clearedCells[i].Row, clearedCells[i].Col].anchoredPosition;
                    }
                    avgPos /= clearedCells.Count;
                    TriggerFloatingScore(avgPos, "+" + scoreAdded, burstAccent);
                }

                if (SettingsService.ScreenShakeEnabled && shakeLevel > 0)
                {
                    if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
                    float magnitude = Mathf.Clamp(6f + shakeLevel * 4.5f, 6f, 22f);
                    _shakeRoutine = StartCoroutine(BoardShakeCoroutine(magnitude, 0.16f));
                }
            }
        }

        private void SpawnPooledShatterBurst(IReadOnlyList<GridPosition> clearedCells, Color burstColor)
        {
            float cellSize = GetCellSizeInCanvasUnits();
            int poolCursor = 0;
            int step = clearedCells.Count > ShardPoolSize ? 2 : 1;

            for (int i = 0; i < clearedCells.Count && poolCursor < ShardPoolSize; i += step)
            {
                Vector2 origin = _cellRects[clearedCells[i].Row, clearedCells[i].Col].anchoredPosition;
                int perCell = clearedCells.Count <= 8 ? 2 : 1;

                for (int s = 0; s < perCell && poolCursor < ShardPoolSize; s++)
                {
                    while (poolCursor < ShardPoolSize && _shards[poolCursor].Active)
                    {
                        poolCursor++;
                    }
                    if (poolCursor >= ShardPoolSize) break;

                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float speed = Random.Range(220f, 520f);
                    float shardSize = cellSize * Random.Range(0.24f, 0.40f);
                    Color c = Color.Lerp(burstColor, Color.white, Random.Range(0.15f, 0.50f));

                    _shards[poolCursor].Rect.sizeDelta = new Vector2(shardSize, shardSize);
                    _shards[poolCursor].Rect.anchoredPosition = origin;
                    _shards[poolCursor].Rect.localRotation = Quaternion.identity;
                    _shards[poolCursor].Rect.localScale = Vector3.one;
                    _shards[poolCursor].Image.color = c;
                    _shards[poolCursor].BaseColor = c;
                    _shards[poolCursor].Velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 130f);
                    _shards[poolCursor].Spin = Random.Range(-380f, 380f);
                    _shards[poolCursor].Elapsed = 0f;
                    _shards[poolCursor].Duration = Random.Range(0.30f, 0.48f);
                    _shards[poolCursor].Active = true;
                    _shards[poolCursor].Go.SetActive(true);
                    _activeShardCount++;
                    poolCursor++;
                }
            }
        }

        private void TriggerFloatingScore(Vector2 origin, string text, Color accent)
        {
            if (_floatingScoreGo == null) return;
            _floatingScoreOrigin = origin;
            _floatingScoreColor = Color.Lerp(accent, Color.white, 0.45f);
            _floatingScoreText.text = text;
            _floatingScoreText.color = _floatingScoreColor;
            _floatingScoreRt.anchoredPosition = origin;
            _floatingScoreRt.localScale = Vector3.one;
            _floatingScoreElapsed = 0f;
            _floatingScoreActive = true;
            _floatingScoreGo.SetActive(true);
        }

        private IEnumerator BoardShakeCoroutine(float magnitude, float duration)
        {
            float elapsed = 0f;
            Vector2 baseOffsetMin = new Vector2(_padding, _padding);
            Vector2 baseOffsetMax = new Vector2(-_padding, -_padding);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float decay = 1f - Mathf.Clamp01(elapsed / duration);
                Vector2 jitter = new Vector2(
                    Random.Range(-magnitude, magnitude) * decay,
                    Random.Range(-magnitude, magnitude) * decay);
                _gridContainer.offsetMin = baseOffsetMin + jitter;
                _gridContainer.offsetMax = baseOffsetMax + jitter;
                yield return null;
            }

            _gridContainer.offsetMin = baseOffsetMin;
            _gridContainer.offsetMax = baseOffsetMax;
        }

        private IEnumerator PulseCellsCoroutine(IReadOnlyList<GridPosition> cells, float peakScale, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * (peakScale - 1f);
                for (int i = 0; i < cells.Count; i++)
                {
                    _cellRects[cells[i].Row, cells[i].Col].localScale = Vector3.one * scale;
                }
                yield return null;
            }

            for (int i = 0; i < cells.Count; i++)
            {
                _cellRects[cells[i].Row, cells[i].Col].localScale = Vector3.one;
            }
        }
    }
}
