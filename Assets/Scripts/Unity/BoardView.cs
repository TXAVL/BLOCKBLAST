using System.Collections;
using System.Collections.Generic;
using BlockBlast.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BlockBlast.Unity
{
    public sealed class BoardView : MonoBehaviour
    {
        private int _boardSize;
        private ProceduralSpriteFactory _sprites;
        private Font _font;
        private Image _frameImage;
        private RectTransform _gridContainer;
        private RectTransform _fxLayer;
        private Image[,] _cellImages;
        private Image[,] _gemImages;
        private RectTransform[,] _cellRects;
        private float _cellSpacing = 6f;
        private float _padding = 12f;
        private Coroutine _shakeRoutine;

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
                    img.sprite = sprites.BlockTileSprite;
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

            // Dedicated FX overlay above cells for shatter shards & floating score popups
            var fxGo = new GameObject("BoardFxLayer", typeof(RectTransform));
            fxGo.transform.SetParent(_gridContainer, false);
            _fxLayer = fxGo.GetComponent<RectTransform>();
            _fxLayer.anchorMin = Vector2.zero;
            _fxLayer.anchorMax = Vector2.one;
            _fxLayer.offsetMin = Vector2.zero;
            _fxLayer.offsetMax = Vector2.zero;

            LayoutCells();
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
            if (_gridContainer == null || _boardSize <= 0)
            {
                return;
            }

            Rect rect = _gridContainer.rect;
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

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
            if (_gridContainer == null || _boardSize <= 0)
            {
                return 80f;
            }

            Rect rect = _gridContainer.rect;
            float boardSpan = Mathf.Min(rect.width, rect.height);
            if (boardSpan <= 0f)
            {
                return 80f;
            }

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

            if (_gridContainer == null || shape == null)
            {
                return false;
            }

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
            if (boardSpan <= 0f)
            {
                return false;
            }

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
                    _cellImages[r, c].color = BlockPalette.GetBlockColor(colorId);
                    _cellRects[r, c].localScale = Vector3.one;
                    _gemImages[r, c].enabled = board.HasGem(r, c);
                }
            }
        }

        public void RenderPreview(BoardGrid board, BlockShape shape, PlacementPreview preview)
        {
            RenderBoard(board);
            if (!preview.IsValid || shape == null)
            {
                return;
            }

            Color pieceColor = BlockPalette.GetBlockColor(shape.ColorId);
            Color ghostColor = Color.Lerp(BlockPalette.EmptyCell, pieceColor, 0.48f);

            for (int i = 0; i < preview.Cells.Count; i++)
            {
                GridPosition pos = preview.Cells[i];
                _cellImages[pos.Row, pos.Col].color = ghostColor;
            }

            if (preview.LinesToClear.TotalLines > 0)
            {
                Color glowColor = Color.Lerp(pieceColor, BlockPalette.ClearHighlight, 0.5f);

                for (int i = 0; i < preview.LinesToClear.Rows.Count; i++)
                {
                    int r = preview.LinesToClear.Rows[i];
                    for (int c = 0; c < _boardSize; c++)
                    {
                        _cellImages[r, c].color = glowColor;
                    }
                }

                for (int i = 0; i < preview.LinesToClear.Cols.Count; i++)
                {
                    int c = preview.LinesToClear.Cols[i];
                    for (int r = 0; r < _boardSize; r++)
                    {
                        _cellImages[r, c].color = glowColor;
                    }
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
                StartCoroutine(FlashClearedCellsCoroutine(clearedCells, burstAccent, 0.24f));
                SpawnShatterBurst(clearedCells, burstAccent);

                if (scoreAdded > 0)
                {
                    Vector2 avgPos = Vector2.zero;
                    for (int i = 0; i < clearedCells.Count; i++)
                    {
                        avgPos += _cellRects[clearedCells[i].Row, clearedCells[i].Col].anchoredPosition;
                    }
                    avgPos /= clearedCells.Count;
                    StartCoroutine(FloatingScoreCoroutine(avgPos, "+" + scoreAdded, burstAccent));
                }

                if (SettingsService.ScreenShakeEnabled && shakeLevel > 0)
                {
                    if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
                    float magnitude = Mathf.Clamp(6f + shakeLevel * 4.5f, 6f, 24f);
                    _shakeRoutine = StartCoroutine(BoardShakeCoroutine(magnitude, 0.18f));
                }
            }
        }

        private void SpawnShatterBurst(IReadOnlyList<GridPosition> clearedCells, Color burstColor)
        {
            if (_fxLayer == null || _sprites == null)
            {
                return;
            }

            // Cap total shards for silky 60 FPS on mid-range Android devices
            int shardsPerCell = clearedCells.Count > 12 ? 2 : 3;
            float cellSize = GetCellSizeInCanvasUnits();

            for (int i = 0; i < clearedCells.Count; i++)
            {
                Vector2 origin = _cellRects[clearedCells[i].Row, clearedCells[i].Col].anchoredPosition;
                for (int s = 0; s < shardsPerCell; s++)
                {
                    StartCoroutine(ShatterShardCoroutine(origin, cellSize * Random.Range(0.24f, 0.42f), burstColor));
                }
            }
        }

        private IEnumerator ShatterShardCoroutine(Vector2 origin, float size, Color color)
        {
            var go = new GameObject("Shard", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_fxLayer, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = origin;

            var img = go.GetComponent<Image>();
            img.sprite = _sprites.BlockTileSprite;
            img.color = Color.Lerp(color, Color.white, Random.Range(0.15f, 0.55f));
            img.raycastTarget = false;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            float speed = Random.Range(240f, 560f);
            Vector2 velocity = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 140f);
            float spin = Random.Range(-420f, 420f);
            float duration = Random.Range(0.32f, 0.52f);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / duration);

                velocity.y -= 1300f * dt;
                rt.anchoredPosition += velocity * dt;
                rt.Rotate(0f, 0f, spin * dt);
                rt.localScale = Vector3.one * (1f - t * 0.75f);

                Color c = img.color;
                c.a = 1f - t;
                img.color = c;
                yield return null;
            }

            Destroy(go);
        }

        private IEnumerator FloatingScoreCoroutine(Vector2 origin, string text, Color accent)
        {
            if (_fxLayer == null || _font == null)
            {
                yield break;
            }

            var go = new GameObject("FloatingScore", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_fxLayer, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300f, 90f);
            rt.anchoredPosition = origin;

            var label = go.GetComponent<Text>();
            label.font = _font;
            label.text = text;
            label.fontSize = 54;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.Lerp(accent, Color.white, 0.45f);
            label.raycastTarget = false;

            float duration = 0.72f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                rt.anchoredPosition = origin + new Vector2(0f, Mathf.Lerp(0f, 130f, t));
                float scale = t < 0.2f ? Mathf.Lerp(0.6f, 1.18f, t / 0.2f) : Mathf.Lerp(1.18f, 0.95f, (t - 0.2f) / 0.8f);
                rt.localScale = Vector3.one * scale;

                Color c = label.color;
                c.a = t < 0.55f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.55f) / 0.45f);
                label.color = c;
                yield return null;
            }

            Destroy(go);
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

        private IEnumerator FlashClearedCellsCoroutine(IReadOnlyList<GridPosition> cells, Color accent, float duration)
        {
            float elapsed = 0f;
            Color flashStart = Color.Lerp(accent, BlockPalette.ClearHighlight, 0.7f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Color c = Color.Lerp(flashStart, BlockPalette.EmptyCell, t);
                float scale = Mathf.Lerp(1.18f, 1.0f, t);

                for (int i = 0; i < cells.Count; i++)
                {
                    GridPosition pos = cells[i];
                    _cellImages[pos.Row, pos.Col].color = c;
                    _cellRects[pos.Row, pos.Col].localScale = Vector3.one * scale;
                }
                yield return null;
            }

            for (int i = 0; i < cells.Count; i++)
            {
                GridPosition pos = cells[i];
                _cellImages[pos.Row, pos.Col].color = BlockPalette.EmptyCell;
                _cellRects[pos.Row, pos.Col].localScale = Vector3.one;
            }
        }
    }
}
