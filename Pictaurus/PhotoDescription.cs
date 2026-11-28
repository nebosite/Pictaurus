using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace Pictaurus
{
    /// <summary>
    /// Reads and writes a photo's description through the Windows property system, the same way
    /// File Explorer edits "Title" in a photo's Details. Windows stores it in the EXIF
    /// ImageDescription field (plus XP Title and XMP), which other photo apps read, and updates
    /// the metadata without re-compressing the picture.
    /// </summary>
    internal static class PhotoDescription
    {
        static readonly HashSet<string> SupportedExtensions =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".jpe", ".tif", ".tiff" };

        // System.Title: Windows maps it to EXIF ImageDescription for photos.
        static PropertyKey TitleKey = new PropertyKey(new Guid("F29F85E0-4FF9-1068-AB91-08002B27B3D9"), 2);

        const int GPS_DEFAULT = 0;
        const int GPS_READWRITE = 2;
        const ushort VT_EMPTY = 0;
        const ushort VT_LPWSTR = 31;

        /// <summary>True for formats that can store a description (JPEG and TIFF).</summary>
        public static bool IsSupported(string path)
        {
            return SupportedExtensions.Contains(Path.GetExtension(path) ?? "");
        }

        /// <summary>The stored description, or "" if there is none.</summary>
        public static string Read(string path)
        {
            IPropertyStore store = Open(path, GPS_DEFAULT);
            try
            {
                PropVariant value;
                Check(store.GetValue(ref TitleKey, out value));
                try
                {
                    return value.vt == VT_LPWSTR ? Marshal.PtrToStringUni(value.pointer) ?? "" : "";
                }
                finally
                {
                    PropVariantClear(ref value);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(store);
            }
        }

        /// <summary>Saves the description into the file. An empty string removes it.</summary>
        public static void Write(string path, string description)
        {
            IPropertyStore store = Open(path, GPS_READWRITE);
            try
            {
                var value = new PropVariant { vt = VT_EMPTY };
                if (!string.IsNullOrEmpty(description))
                {
                    value.vt = VT_LPWSTR;
                    value.pointer = Marshal.StringToCoTaskMemUni(description);
                }
                try
                {
                    Check(store.SetValue(ref TitleKey, ref value));
                    Check(store.Commit());
                }
                finally
                {
                    PropVariantClear(ref value);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(store); // releases the file
            }
        }

        static IPropertyStore Open(string path, int flags)
        {
            Guid iid = typeof(IPropertyStore).GUID;
            IPropertyStore store;
            Check(SHGetPropertyStoreFromParsingName(Path.GetFullPath(path), IntPtr.Zero, flags, ref iid, out store));
            return store;
        }

        static void Check(int hresult)
        {
            if (hresult < 0) Marshal.ThrowExceptionForHR(hresult);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHGetPropertyStoreFromParsingName(string path, IntPtr bindContext, int flags, ref Guid iid,
            [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);

        [DllImport("ole32.dll")]
        static extern int PropVariantClear(ref PropVariant value);

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        struct PropertyKey
        {
            public PropertyKey(Guid formatId, uint propertyId)
            {
                this.formatId = formatId;
                this.propertyId = propertyId;
            }

            readonly Guid formatId;
            readonly uint propertyId;
        }

        /// <summary>PROPVARIANT: 16 bytes on 32-bit, 24 bytes on 64-bit.</summary>
        [StructLayout(LayoutKind.Sequential)]
        struct PropVariant
        {
            public ushort vt;
            ushort reserved1, reserved2, reserved3;
            public IntPtr pointer;
            IntPtr pointer2;
        }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint count);
            [PreserveSig] int GetAt(uint index, out PropertyKey key);
            [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
            [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
            [PreserveSig] int Commit();
        }
    }
}
