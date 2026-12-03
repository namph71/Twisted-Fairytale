#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class MeasureIsoSlope
{
    [MenuItem("Tools/Measure Iso Slope")]
    private static void Measure()
    {
        var t = Selection.transforms;
        if (t.Length != 2) { Debug.LogWarning("Chọn đúng 2 object nằm trên cùng 1 mép hành lang"); return; }
        Vector2 d = t[1].position - t[0].position;
        Debug.Log($"[Iso] isoYScale = {Mathf.Abs(d.y / d.x):0.000}");
    }
}
#endif