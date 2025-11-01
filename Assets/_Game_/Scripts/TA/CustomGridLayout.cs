using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;



[AddComponentMenu("Layout/CustomGrid")]
public class CustomGridLayout : LayoutGroup
{
    public enum FitType { SQUARE, WIDTH, HEIGHT, FIXEDROWS, FIXEDCOLUMNS}

    public FitType _fitType;
    public int _rows;
    public int _columns;
    public Vector2 _cellSize;
    public Vector2 _spacing;
    public bool _fitX;
    public bool _fitY;

    #region Cached
    private int _count;

    private int _root;
    private float _parentWidth;
    private float _parentHeight;

    private float _cellHeight;
    private float _cellWidth;

    private int _columnCount = 0;
    private int _rowCount = 0;

    private float xPos;
    private float yPos;

    #endregion

    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();
        //
        _count = rectChildren.Count;
        if (_fitType == FitType.SQUARE || _fitType == FitType.WIDTH || _fitType == FitType.HEIGHT)
        {
            _fitX = true;
            _fitY = true;
            //
            _root = Mathf.CeilToInt(Mathf.Sqrt(_count));
            _rows = _root;
            _columns = _root;
        }

        if (_fitType == FitType.WIDTH||_fitType==FitType.FIXEDCOLUMNS)
        {
            _rows = Mathf.CeilToInt(_count / (float)_columns);
        }
        if (_fitType == FitType.HEIGHT||_fitType==FitType.FIXEDROWS)
        {
            _columns = Mathf.CeilToInt(_count / (float)_rows);
        }

        _parentWidth = rectTransform.rect.width;
        _parentHeight = rectTransform.rect.height;

        _cellWidth = (_parentWidth - (padding.right + padding.left + _spacing.x * (_columns - 1))) / (float)_columns;
        _cellHeight = (_parentHeight - (padding.bottom + padding.top + _spacing.y * (_rows - 1))) / (float)_rows;

        _cellSize.x = _fitX ? _cellWidth : _cellSize.x;
        _cellSize.y = _fitY ? _cellHeight : _cellSize.y;

        //
        for(int i = 0; i<_count; i++)
        {
            _rowCount = i / _columns;
            _columnCount = i % _columns;
            //
            var item = rectChildren[i];

            xPos = ((_cellSize.x + _spacing.x) * _columnCount) + padding.left;
            yPos = ((_cellSize.y + _spacing.y) * _rowCount) + padding.top;

            SetChildAlongAxis(item, 0, xPos, _cellSize.x);
            SetChildAlongAxis(item, 1, yPos, _cellSize.y);
        }

    }
    #region Extra
    public override void CalculateLayoutInputVertical()
    {
    }

    public override void SetLayoutHorizontal()
    {
    }

    public override void SetLayoutVertical()
    {
    }
    #endregion
}
