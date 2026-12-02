using System;
using System.Collections.Generic;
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

        private readonly List<Image> _blockImages = new List<Image>();
        private bool _isDragging;
        private bool _isInteractable = true;
        private int _activePointerId = int.MinValue;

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
        }

        public void SetShape(BlockShape shape, bool canBePlaced)
        {
            CancelDragIfActive();
            Shape = shape;
            _isInteractable = shape != null && canBePlaced;
            RebuildVisuals(TrayCellSize, TrayCellSpacing, canBePlaced ? 1f : 0.35f);
        }

        public void UpdatePlaceableState(bool canBePlaced)
        {
            _isInteractable = Shape != null && canBePlaced;
            if (!_isDragging && Shape != null)
            {
                Color baseColor = BlockPalette.GetBlockColor(Shape.ColorId);
                baseColor.a = canBePlaced ? 1f : 0.35f;
                for (int i = 0; i < _blockImages.Count; i++)
                {
                    _blockImages[i].color = baseColor;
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

            // Resize piece to exact board cell size and move to top drag layer
            float boardCellSize = _getBoardCellSize != null ? _getBoardCellSize() : 80f;
            float boardSpacing = _getBoardCellSpacing != null ? _getBoardCellSpacing() : 6f;
            RebuildVisuals(boardCellSize, boardSpacing, 0.96f);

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
                    RebuildVisuals(TrayCellSize, TrayCellSpacing, _isInteractable ? 1f : 0.35f);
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
                // Lift piece above finger on touch screens
                float lift = FingerLiftCanvasUnits;
                if (Shape != null)
                {
                    float boardCellSize = _getBoardCellSize != null ? _getBoardCellSize() : 80f;
                    lift = Mathf.Max(FingerLiftCanvasUnits, Shape.Height * boardCellSize * 0.55f + 60f);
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

        private void RebuildVisuals(float cellSize, float spacing, float alpha)
        {
            for (int i = 0; i < _blockImages.Count; i++)
            {
                if (_blockImages[i] != null)
                {
                    Destroy(_blockImages[i].gameObject);
                }
            }
            _blockImages.Clear();

            if (Shape == null)
            {
                return;
            }

            // Fit large pieces (e.g. 5x1 or 3x3) cleanly inside tray slot when not dragging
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

            for (int i = 0; i < Shape.Cells.Count; i++)
            {
                GridPosition cell = Shape.Cells[i];
                var go = new GameObject("Block_" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_pieceContainer, false);

                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(effectiveCell, effectiveCell);
                rt.anchoredPosition = new Vector2(
                    startX + cell.Col * (effectiveCell + effectiveSpacing),
                    startY - cell.Row * (effectiveCell + effectiveSpacing));

                var img = go.GetComponent<Image>();
                img.sprite = _sprites.BlockTileSprite;
                img.color = color;
                img.raycastTarget = false;

                _blockImages.Add(img);
            }
        }
    }
}
