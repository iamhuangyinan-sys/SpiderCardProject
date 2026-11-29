using System;
using System.Globalization;

public static class RelicHelper
{
    public static RelicConfig GetConfig(E_RelicEnum id)
    {
        return Enum.IsDefined(typeof(E_RelicEnum), id)
            ? ConfigHelper.Get<RelicConfig>(((int)id).ToString(CultureInfo.InvariantCulture))
            : null;
    }

    public static bool TryGetId(string configId, out E_RelicEnum id)
    {
        id = default;
        if (!int.TryParse(configId, NumberStyles.None, CultureInfo.InvariantCulture, out int value)) return false;

        var candidate = (E_RelicEnum)value;
        if (GetConfig(candidate)?.Id != configId) return false;

        id = candidate;
        return true;
    }
}
