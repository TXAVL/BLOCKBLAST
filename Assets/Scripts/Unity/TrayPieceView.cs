using System;
using BlockBlast.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockBlast.Unity
{
    public sealed class TrayPieceView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float TrayCellSize = 38f;
        private const float TrayCellSpacing = 4f;
        private const float FingerLiftCanvasUnits = 160f;
        private const int MaxBlockPoolSize = 9; // Largest piece is 3x3 = 9 cells

        public int SlotIndex { get; private set; }
        public BlockShape Shape { get; private set; }

        private ProceduralSpriteFactory _sprites;
        private RectTransform _dragLayer;
        private RectTransform _pieceContainer;
        private Canvas _rootCanvas;
        private Func<float> _getBoardCellSize;
        private Func<float> _getBoardCellSpacing;
        private Action<TrayPieceView> _onDragStarted;
        private Action<TrayPieceView, Vector2> _onDragMoved;
        private Action<TrayPieceView, Vector2> _onDragReleased;
        private Action<TrayPieceView> _onDragCancelled;

        private readonly Image[] _blockPool = new Image[MaxBlockPoolSize];
        private readonly RectTransform[] _blockRectPool = new RectTransform[MaxBlockPoolSize];
        private bool _isDragging;
        private bool _isInteractable = true;
        private int _activePointerId = int.MinValue;
        private float _cachedBoardCellSize = 80f;

        public void Initialize(
            int slotIndex,
            ProceduralSpriteFactory sprites,
            RectTransform dragLayer,
            Canvas rootCanvas,
            Func<float> getBoardCellSize,
            Func<float> getBoardCellSpacing,
            Action<TrayPieceView> onDragStarted,
            Action<TrayPieceView, Vector2> onDragMoved,
            Action<TrayPieceView, Vector2> onDragReleased,
            Action<TrayPieceView> onDragCancelled)
        {
            SlotIndex = slotIndex;
            _sprites = sprites;
            _dragLayer = dragLayer;
            _rootCanvas = rootCanvas;
            _getBoardCellSize = getBoardCellSize;
            _getBoardCellSpacing = getBoardCellSpacing;
            _onDragStarted = onDragStarted;
            _onDragMoved = onDragMoved;
            _onDragReleased = onDragReleased;
            _onDragCancelled = onDragCancelled;

            // Invisible hit target covering the full slot for comfortable thumb grabs on Android
            var hitArea = gameObject.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0.001f);
            hitArea.raycastTarget = true;

            var containerGo = new GameObject("PieceContainer_" + slotIndex, typeof(RectTransform));
            containerGo.transform.SetParent(transform, false);
            _pieceContainer = containerGo.GetComponent<RectTransform>();
            _pieceContainer.anchorMin = new Vector2(0.5f, 0.5f);
            _pieceContainer.anchorMax = new Vector2(0.5f, 0.5f);
            _pieceContainer.pivot = new Vector2(0.5f, 0.5f);
            _pieceContainer.anchoredPosition = Vector2.zero;

            // Pre-allocate 9 reusable block tiles (zero Instantiate/Destroy during gameplay)
            for (int i = 0; i < MaxBlockPoolSize; i++)
            {
                var go = new GameObject("Block_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_pieceContainer, false);

                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);

                var img = go.GetComponent<Image>();
                img.sprite = _sprites.BlockTileSprite;
                img.raycastTarget = false;

                go.SetActive(false);
                _blockPool[i] = img;
                _blockRectPool[i] = rt;
            }
        }

        public void SetShape(BlockShape shape, bool canBePlaced)
        {
            CancelDragIfActive();
            Shape = shape;
            _isInteractable = shape != null && canBePlaced;
            LayoutPooledVisuals(TrayCellSize, TrayCellSpacing, canBePlaced ? 1f : 0.35f);
        }

        public void UpdatePlaceableState(bool canBePlaced)
        {
            _isInteractable = Shape != null && canBePlaced;
            if (!_isDragging && Shape != null)
            {
                Color baseColor = BlockPalette.GetBlockColor(Shape.ColorId);
                baseColor.a = canBePlaced ? 1f : 0.35f;
                int count = Mathf.Min(Shape.Cells.Count, MaxBlockPoolSize);
                for (int i = 0; i < count; i++)
                {
                    _blockPool[i].color = baseColor;
                }
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Shape == null || !_isInteractable || _isDragging)
            {
                return;
            }

            _isDragging = true;
            _activePointerId = eventData.pointerId;

            _cachedBoardCellSize = _getBoardCellSize != null ? _getBoardCellSize() : 80f;
            float boardSpacing = _getBoardCellSpacing != null ? _getBoardCellSpacing() : 6f;
            LayoutPooledVisuals(_cachedBoardCellSize, boardSpacing, 0.96f);

            _pieceContainer.SetParent(_dragLayer, false);
            _onDragStarted?.Invoke(this);
            UpdateDraggedPosition(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId)
            {
                return;
            }

            UpdateDraggedPosition(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId)
            {
                return;
            }

            Vector2 liftedScreenPos = GetPieceCenterScreenPosition(eventData.pressEventCamera);
            ReturnContainerToSlot();
            _isDragging = false;
            _activePointerId = int.MinValue;

            _onDragReleased?.Invoke(this, liftedScreenPos);
        }

        private void OnDisable()
        {
            CancelDragIfActive();
        }

        private void CancelDragIfActive()
        {
            if (!_isDragging)
            {
                return;
            }

            ReturnContainerToSlot();
            _isDragging = false;
            _activePointerId = int.MinValue;
            _onDragCancelled?.Invoke(this);
        }

        private void ReturnContainerToSlot()
        {
            if (_pieceContainer != null)
            {
                _pieceContainer.SetParent(transform, false);
                _pieceContainer.anchoredPosition = Vector2.zero;
                if (Shape != null)
                {
                    LayoutPooledVisuals(TrayCellSize, TrayCellSpacing, _isInteractable ? 1f : 0.35f);
                }
            }
        }

        private void UpdateDraggedPosition(PointerEventData eventData)
        {
            Camera cam = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _rootCanvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _dragLayer,
                    eventData.position,
                    cam,
                    out Vector2 localPoint))
            {
                float lift = FingerLiftCanvasUnits;
                if (Shape != null)
                {
                    lift = Mathf.Max(FingerLiftCanvasUnits, Shape.Height * _cachedBoardCellSize * 0.55f + 60f);
                }

                _pieceContainer.anchoredPosition = localPoint + new Vector2(0f, lift);
                Vector2 liftedScreenPos = GetPieceCenterScreenPosition(cam);
                _onDragMoved?.Invoke(this, liftedScreenPos);
            }
        }

        private Vector2 GetPieceCenterScreenPosition(Camera cam)
        {
            Camera uiCam = _rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam;
            return RectTransformUtility.WorldToScreenPoint(uiCam, _pieceContainer.position);
        }

        private void LayoutPooledVisuals(float cellSize, float spacing, float alpha)
        {
            if (Shape == null)
            {
                for (int i = 0; i < MaxBlockPoolSize; i++)
                {
                    if (_blockPool[i] != null && _blockPool[i].gameObject.activeSelf)
                    {
                        _blockPool[i].gameObject.SetActive(false);
                    }
                }
                return;
            }

            float effectiveCell = cellSize;
            float effectiveSpacing = spacing;
            if (!_isDragging)
            {
                float maxDim = Mathf.Max(Shape.Width, Shape.Height);
                if (maxDim >= 4)
                {
                    effectiveCell = cellSize * 0.78f;
                    effectiveSpacing = spacing * 0.8f;
                }
            }

            float totalW = Shape.Width * effectiveCell + (Shape.Width - 1) * effectiveSpacing;
            float totalH = Shape.Height * effectiveCell + (Shape.Height - 1) * effectiveSpacing;
            float startX = -totalW * 0.5f + effectiveCell * 0.5f;
            float startY = totalH * 0.5f - effectiveCell * 0.5f;

            Color color = BlockPalette.GetBlockColor(Shape.ColorId);
            color.a = alpha;

            int activeCount = Mathf.Min(Shape.Cells.Count, MaxBlockPoolSize);
            for (int i = 0; i < MaxBlockPoolSize; i++)
            {
                if (i < activeCount)
                {
                    GridPosition cell = Shape.Cells[i];
                    RectTransform rt = _blockRectPool[i];
                    Image img = _blockPool[i];

                    if (!img.gameObject.activeSelf)
                    {
                        img.gameObject.SetActive(true);
                    }

                    rt.sizeDelta = new Vector2(effectiveCell, effectiveCell);
                    rt.anchoredPosition = new Vector2(
                        startX + cell.Col * (effectiveCell + effectiveSpacing),
                        startY - cell.Row * (effectiveCell + effectiveSpacing));
                    img.color = color;
                }
                else if (_blockPool[i].gameObject.activeSelf)
                {
                    _blockPool[i].gameObject.SetActive(false);
                }
            }
        }
    }
}
