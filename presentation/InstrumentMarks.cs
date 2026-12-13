using System.Collections.Generic;
using UnityEngine;

namespace Baiye.EcologyCulture.Presentation
{
    // Small non-interactive marks, relative to the footprint's bottom centre.
    // Pool strokes per building. The building owns their lifetime and visibility.
    internal sealed class InstrumentMarks : MonoBehaviour
    {
        readonly List<LineRenderer> strokes = new List<LineRenderer>();
        Material material;
        Vector3 origin;
        int used, last = int.MinValue;
        bool unavailable;
        internal bool Begin(int state)
        {
            if (last == state || unavailable) return false;
            var building = GetComponent<Building>();
            var cells = building?.PlacementCells;
            if (cells == null || cells.Length == 0 || Grid.WidthInCells <= 0) return false;
            int first=int.MaxValue, right=0, left=int.MaxValue;
            foreach (int cell in cells) {
                if (!Grid.IsValidCell(cell)) return false;
                first=Mathf.Min(first,cell);
                int x=cell%Grid.WidthInCells;
                left=Mathf.Min(left,x); right=Mathf.Max(right,x);
            }
            if (material == null) {
                var shader = Shader.Find("Sprites/Default");
                if (shader == null) { unavailable=true; return false; }
                material = new Material(shader);
            }
            origin=Grid.CellToPosCBC(first,Grid.SceneLayer.FXFront2);
            origin.x += (right+left)*.5f-first%Grid.WidthInCells;
            last=state; used=0;
            foreach(var s in strokes) s.enabled=false;
            return true;
        }
        internal void Draw(Color color, float width, params float[] xy)
        {
            if (used == strokes.Count) {
                var go=new GameObject("Instrument mark");
                go.layer=gameObject.layer;
                go.transform.SetParent(transform,false);
                var line=go.AddComponent<LineRenderer>();
                line.sharedMaterial=material; line.useWorldSpace=true; line.numCapVertices=2;
                line.numCornerVertices=2; strokes.Add(line);
            }
            var stroke=strokes[used++];
            stroke.startWidth=stroke.endWidth=width;
            stroke.startColor=stroke.endColor=color;
            stroke.positionCount=xy.Length/2;
            for(int i=0;i<xy.Length;i+=2)
                stroke.SetPosition(i/2,origin+new Vector3(xy[i],xy[i+1],0));
            stroke.enabled=true;
        }
        void OnDestroy() { if(material!=null) Destroy(material); }
    }
}
