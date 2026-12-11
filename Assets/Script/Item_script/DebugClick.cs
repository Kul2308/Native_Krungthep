using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class DebugClick : MonoBehaviour
{
    void Update()
    {
        if (!Input.GetMouseButtonDown(0)) return;

        if (EventSystem.current == null)
        {
            Debug.LogError("DebugClick: ไม่มี EventSystem ในซีนนี้ (สร้างด้วย GameObject > UI > Event System)");
            return;
        }

        var data = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);

        if (results.Count == 0) { Debug.Log("DebugClick: คลิกแล้วไม่โดน UI ตัวไหนเลย"); return; }

        string s = "DebugClick: คลิกโดน (บนสุดก่อน) -> ";
        foreach (var r in results) s += r.gameObject.name + " > ";
        Debug.Log(s);
    }
}