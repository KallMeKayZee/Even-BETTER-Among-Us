using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine.UI;

namespace BetterAmongUs.Utilities;

/// <summary>
/// Puts newly made game objects into the game's own fields in a way the game's garbage collector notices.
/// Il2CppInterop's generated setters (<c>menu.Tabs = ...</c>, <c>button.OnClick = new()</c>) write the pointer
/// without telling the collector. The game collects in small steps, so a new array or event that only such a field
/// points to can be freed while it is still in use, and the game crashes the next time it reads it.
/// </summary>
internal static class GcSafe
{
    /// <summary>Sets a reference field of a game object and tells the garbage collector about it.</summary>
    internal static void SetField(Il2CppObjectBase owner, string field, Il2CppObjectBase value)
    {
        IntPtr obj = owner.Pointer;
        IntPtr info = IL2CPP.il2cpp_class_get_field_from_name(IL2CPP.il2cpp_object_get_class(obj), field);
        if (info == IntPtr.Zero)
            throw new MissingFieldException(owner.GetType().FullName, field);

        IntPtr target = obj + (int)IL2CPP.il2cpp_field_get_offset(info);
        IL2CPP.il2cpp_gc_wbarrier_set_field(obj, target, value.Pointer);
        GC.KeepAlive(value);
        GC.KeepAlive(owner);
    }

    /// <summary>Makes a game array out of the items, with every slot known to the garbage collector.</summary>
    internal static Il2CppReferenceArray<T> ToGameArray<T>(IReadOnlyList<T> items) where T : Il2CppObjectBase
    {
        var array = new Il2CppReferenceArray<T>(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null)
                continue;
            // An array is a header of four pointers (class, monitor, bounds, length) and then its slots
            IntPtr slot = array.Pointer + (4 + i) * IntPtr.Size;
            IL2CPP.il2cpp_gc_wbarrier_set_field(array.Pointer, slot, items[i].Pointer);
        }
        GC.KeepAlive(items);
        return array;
    }

    /// <summary>Gives the button a new, empty click event.</summary>
    internal static void ResetOnClick(this PassiveButton button)
        => SetField(button, nameof(PassiveButton.OnClick), new Button.ButtonClickedEvent());
}
