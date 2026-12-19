using ACE.Database;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;

namespace ACE.Server.WorldObjects;

public class Stackable : WorldObject
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public Stackable(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public Stackable(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();

        // crafts made before their grades were renamed take the current name
        CraftGrades.RefreshName(this);

        RefreshUseFromWeenie();
    }

    /// <summary>
    /// A stack keeps the use settings it was made with, so a crafting material that was dropped before
    /// it became usable in a craft takes its weenie's ItemUseable, TargetType and Use text
    /// </summary>
    private void RefreshUseFromWeenie()
    {
        if (ItemUseable is not (null or Usable.No))
        {
            return;
        }

        var weenie = DatabaseManager.World.GetCachedWeenie(WeenieClassId);
        var useable = weenie?.GetProperty(PropertyInt.ItemUseable);

        if (useable is null or (int)Usable.No)
        {
            return;
        }

        ItemUseable = (Usable)useable.Value;

        var targetType = weenie.GetProperty(PropertyInt.TargetType);

        if (targetType != null)
        {
            SetProperty(PropertyInt.TargetType, targetType.Value);
        }

        var use = weenie.GetProperty(PropertyString.Use);

        if (use != null)
        {
            SetProperty(PropertyString.Use, use);
        }
    }

    private void SetEphemeralValues()
    {
        if (!StackSize.HasValue)
        {
            StackSize = 1;
        }

        if (!MaxStackSize.HasValue)
        {
            MaxStackSize = 1;
        }

        if (!Value.HasValue)
        {
            Value = 0;
        }

        if (!EncumbranceVal.HasValue)
        {
            EncumbranceVal = 0;
        }

        if (!StackUnitEncumbrance.HasValue)
        {
            if (StackSize > 1)
            {
                StackUnitEncumbrance = EncumbranceVal / StackSize;
            }
            else
            {
                StackUnitEncumbrance = EncumbranceVal;
            }
        }

        if (!StackUnitValue.HasValue)
        {
            if (StackSize > 1)
            {
                StackUnitValue = Value / StackSize;
            }
            else
            {
                StackUnitValue = Value;
            }
        }

        // This is needed to fix stackables that were created before we removed the [Ephemeral] attribute from Encumbranceval and Value
        // In the distance future, this can be removed. 2019-02-13 Mag-nus
        if (MaxStackSize > 1)
        {
            EncumbranceVal = (StackUnitEncumbrance ?? 0) * (StackSize ?? 1);
            Value = (StackUnitValue ?? 0) * (StackSize ?? 1);
        }
    }

    public override void ActOnUse(WorldObject wo)
    {
        // Do nothing
    }
}
