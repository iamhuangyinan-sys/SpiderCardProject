using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 将 LevelEventConfig 的事件 ID 映射到发牌前的行为。
/// CardsManager 等待事件结束后统一发牌。事件 ID 为 0 时直接发牌。
/// </summary>
public static class LevelEventRegistry
{
    public delegate IEnumerator LevelEventRoutine(CardTableRandom random);

    private static readonly Dictionary<int, LevelEventRoutine> Routines = new()
    {
        { 10001, random => WashIn("210007", 1, random) },
        { 20001, random => WashIn("710001", 2, random) },
        { 20002, random => WashIn("710001", 3, random) },
        { 20003, random => WashIn("710002", 3, random) },
        { 30001, random => WashIn("710011", 1, random) },
        { 30002, random => WashIn("710011", 2, random) },
        { 30003, random => WashIn("710011", 3, random) }
    };

    public static bool HasHandler(int eventId) => Routines.ContainsKey(eventId);

    public static LevelEventRoutine Get(int eventId)
    {
        if (eventId == 0) return null;
        if (Routines.TryGetValue(eventId, out var routine)) return routine;

        Debug.LogWarning($"[LevelEventRegistry] 事件 {eventId} 没有注册处理逻辑，按无事件处理");
        return null;
    }

    private static IEnumerator WashIn(string cardPresetId, int count, CardTableRandom random)
    {
        var defs = new List<CardDef>(count);
        for (int i = 0; i < count; i++)
        {
            if (!random.TryCreateEventCard(cardPresetId, out var def)) yield break;
            defs.Add(def);
        }

        yield return CardsManager.Instance.WashInAndWait(defs);
    }
}
