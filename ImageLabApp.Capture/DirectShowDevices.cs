using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace ImageLabApp.Capture;

internal static class DirectShowDevices
{
    #region Atributos
    //******************************************************************
    //************************** begin region **************************
    //*************************** Atributos ****************************
    //******************************************************************

    private static readonly Guid ClsidSystemDeviceEnum = new("62BE5D10-60EB-11d0-BD3B-00A0C911CE86");

    private static readonly Guid VideoInputDeviceCategory = new("860BB310-5D01-11d0-BD3B-00A0C911CE86");

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Tipos anidados
    //******************************************************************
    //************************** begin region **************************
    //************************* Tipos anidados *************************
    //******************************************************************

    [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ICreateDevEnum
    {
        [PreserveSig]
        int CreateClassEnumerator(ref Guid pType, out IEnumMoniker? ppEnumMoniker, int dwFlags);
    }

    [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyBag
    {
        [PreserveSig]
        int Read([MarshalAs(UnmanagedType.LPWStr)] string propName,
                 [MarshalAs(UnmanagedType.Struct)] ref object? value,
                 IntPtr errorLog);

        [PreserveSig]
        int Write([MarshalAs(UnmanagedType.LPWStr)] string propName,
                  [MarshalAs(UnmanagedType.Struct)] ref object value);
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static List<string> ListNames()
    {
        var names = new List<string>();
        Type? enumType = Type.GetTypeFromCLSID(ClsidSystemDeviceEnum);
        if (enumType is null) return names;

        object? comObj = null;
        IEnumMoniker? enumMoniker = null;
        try
        {
            comObj = Activator.CreateInstance(enumType);
            if (comObj is not ICreateDevEnum devEnum) return names;

            Guid category = VideoInputDeviceCategory;

            if (devEnum.CreateClassEnumerator(ref category, out enumMoniker, 0) != 0 || enumMoniker is null)
                return names;

            var monikers = new IMoniker[1];
            while (enumMoniker.Next(1, monikers, IntPtr.Zero) == 0)
            {
                var moniker = monikers[0];
                try
                {
                    names.Add(ReadFriendlyName(moniker) ?? $"Cámara {names.Count}");
                }
                finally
                {
                    Marshal.ReleaseComObject(moniker);
                }
            }
        }
        catch
        {

        }
        finally
        {
            if (enumMoniker is not null) Marshal.ReleaseComObject(enumMoniker);
            if (comObj is not null) Marshal.ReleaseComObject(comObj);
        }
        return names;
    }

    private static string? ReadFriendlyName(IMoniker moniker)
    {
        Guid bagId = typeof(IPropertyBag).GUID;
        object? bagObj = null;
        try
        {
            moniker.BindToStorage(null, null, ref bagId, out bagObj);
            if (bagObj is not IPropertyBag bag) return null;

            object? value = null;
            return bag.Read("FriendlyName", ref value, IntPtr.Zero) == 0
                ? value as string
                : null;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (bagObj is not null) Marshal.ReleaseComObject(bagObj);
        }
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
