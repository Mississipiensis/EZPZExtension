// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
#if FERRITE
using Ferrite;
#else
using UnityEngine;
#endif

namespace EZPZ.UI
{
    // Splits an Area into a grid of equal cells and hands out one cell per index. Cells are given as
    // offsets from the parent's center (Anchor.Center), so the Area is in the same space.
    //
    // Cell size comes from FixedSize when set, otherwise the Area (less padding and spacing) is
    // divided by the column and row counts. Counts come from FixedCount, the constructor, or for a
    // fixed size with no count, from how many cells fit.
    public abstract class BaseLayoutGroup
    {
        protected int m_Columns;
        protected int m_Rows;
        protected bool m_IsScrollable;
        protected Vector2 m_Size;
        protected Vector2 m_ViewportSize;
        protected Vector2 m_FixedSize;
        protected Vector2Int m_FixedCount;
        protected Vector2 m_Offset;
        protected Area m_Area;
        protected Spacing m_Spacing;
        protected Padding m_Padding;
        protected Axis m_Axis;
        protected Corner m_Corner;
        private bool _dirty = true;
        // The counts the group was made with; 0 means "as many as fit", worked out again on every change.
        private readonly int _columns;
        private readonly int _rows;

        protected BaseLayoutGroup(int columns, int rows, Axis axis)
        {
            m_Columns = _columns = columns;
            m_Rows = _rows = rows;
            m_Axis = axis;
            m_Area = Area.full;
        }

        public Area Area { get => m_Area; set { m_Area = value; _dirty = true; } }
        public Axis Axis { get => m_Axis; set { m_Axis = value; _dirty = true; } }
        public Spacing Spacing { get => m_Spacing; set { m_Spacing = value; _dirty = true; } }
        public Padding Padding { get => m_Padding; set { m_Padding = value; _dirty = true; } }
        public Corner Corner { get => m_Corner; set { m_Corner = value; _dirty = true; } }
        public Vector2 FixedSize { get => m_FixedSize; set { m_FixedSize = value; _dirty = true; } }
        public Vector2Int FixedCount { get => m_FixedCount; set { m_FixedCount = value; _dirty = true; } }
        public bool IsScrollable { get => m_IsScrollable; set { m_IsScrollable = value; _dirty = true; } }
        public Vector2 ViewportSize { get => m_ViewportSize; set { m_ViewportSize = value; _dirty = true; } }

        public bool HasFixedSize => m_FixedSize.x > 0f && m_FixedSize.y > 0f;

        public int PerPage
        {
            get
            {
                if (_dirty) RecalculateSize();
                return Math.Max(1, m_Columns) * Math.Max(1, m_Rows);
            }
        }

        public bool HasPreviousPage(int page) => page > 0;

        public bool HasNextPage(int page, int count) => count > ((long)page + 1) * PerPage;

        public void RecalculateSize()
        {
            _dirty = false;
            float width = m_Area.Width - m_Padding.Horizontal;
            float height = m_Area.Height - m_Padding.Vertical;

            m_Columns = m_FixedCount.x > 0 ? m_FixedCount.x : _columns;
            m_Rows = m_FixedCount.y > 0 ? m_FixedCount.y : _rows;

            if (HasFixedSize)
            {
                m_Size = m_FixedSize;
                if (m_Columns <= 0) m_Columns = MaxInSpace(width, m_Size.x, m_Spacing.Horizontal);
                if (m_Rows <= 0) m_Rows = MaxInSpace(height, m_Size.y, m_Spacing.Vertical);
            }
            else
            {
                int columns = Math.Max(1, m_Columns), rows = Math.Max(1, m_Rows);
                m_Size = new Vector2((width - m_Spacing.Horizontal * (columns - 1)) / columns, (height - m_Spacing.Vertical * (rows - 1)) / rows);
            }
        }

        // How many cells of the given size fit in the space, counting the gaps between them.
        public static int MaxInSpace(float space, float size, float spacing)
        {
            if (size <= 0f) return 0;
            return Math.Max(0, (int)Math.Floor((space + spacing) / (size + spacing)));
        }

        public void IndexToCoordinates(int index, out int column, out int row)
        {
            if (_dirty) RecalculateSize();
            int columns = Math.Max(1, m_Columns), rows = Math.Max(1, m_Rows);
            if (m_Axis == Axis.Horizontal)
            {
                column = index % columns;
                row = index / columns;
            }
            else
            {
                row = index % rows;
                column = index / rows;
            }
        }

        public void Evaluate(int index, out Anchor anchor, out Offset offset)
        {
            if (_dirty) RecalculateSize();
            IndexToCoordinates(index, out int column, out int row);

            float w = m_Size.x, h = m_Size.y;
            float stepX = w + m_Spacing.Horizontal, stepY = h + m_Spacing.Vertical;
            float left = m_Area.Left + m_Padding.Left, right = m_Area.Right - m_Padding.Right;
            float bottom = m_Area.Bottom + m_Padding.Bottom, top = m_Area.Top - m_Padding.Top;

            float xMin, yMax;
            switch (m_Corner)
            {
                case Corner.TopRight:
                    xMin = right - w - column * stepX;
                    yMax = top - row * stepY;
                    break;
                case Corner.BottomLeft:
                    xMin = left + column * stepX;
                    yMax = bottom + h + row * stepY;
                    break;
                case Corner.BottomRight:
                    xMin = right - w - column * stepX;
                    yMax = bottom + h + row * stepY;
                    break;
                case Corner.Centered:
                    int columns = Math.Max(1, m_Columns), rows = Math.Max(1, m_Rows);
                    float totalW = columns * w + (columns - 1) * m_Spacing.Horizontal;
                    float totalH = rows * h + (rows - 1) * m_Spacing.Vertical;
                    xMin = (left + right) * 0.5f - totalW * 0.5f + column * stepX;
                    yMax = (bottom + top) * 0.5f + totalH * 0.5f - row * stepY;
                    break;
                default:
                    xMin = left + column * stepX;
                    yMax = top - row * stepY;
                    break;
            }

            anchor = Anchor.Center;
            offset = new Offset(xMin, yMax - h, xMin + w, yMax);
        }
    }

    public class GridLayoutGroup : BaseLayoutGroup
    {
        public GridLayoutGroup(int columns, int rows, Axis axis) : base(columns, rows, axis) { }

        public GridLayoutGroup(Axis axis) : base(0, 0, axis) { }
    }

    public class VerticalLayoutGroup : BaseLayoutGroup
    {
        public VerticalLayoutGroup() : base(1, 0, Axis.Vertical) { }

        public VerticalLayoutGroup(int rows) : base(1, rows, Axis.Vertical) { }
    }

    public class HorizontalLayoutGroup : BaseLayoutGroup
    {
        public HorizontalLayoutGroup() : base(0, 1, Axis.Horizontal) { }

        public HorizontalLayoutGroup(int columns) : base(columns, 1, Axis.Horizontal) { }
    }
}
