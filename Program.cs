using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace SevenZipIconPatcher
{
    internal sealed class IconMapping
    {
        public readonly int Index;
        public readonly bool IsStringName;
        public readonly string StringName;
        public readonly ushort IntId;
        public readonly string Label;
        public readonly string ResourceName;
        public readonly string SourceFileName;

        public IconMapping(int index, string stringName, string label, string resourceName, string sourceFileName)
        {
            Index = index;
            IsStringName = true;
            StringName = stringName;
            IntId = 0;
            Label = label;
            ResourceName = resourceName;
            SourceFileName = sourceFileName;
        }

        public IconMapping(int index, ushort intId, string label, string resourceName, string sourceFileName)
        {
            Index = index;
            IsStringName = false;
            StringName = null;
            IntId = intId;
            Label = label;
            ResourceName = resourceName;
            SourceFileName = sourceFileName;
        }

        public string DisplayId
        {
            get { return IsStringName ? ("\"" + StringName + "\"") : IntId.ToString(); }
        }

        public ResourceKey ToKey()
        {
            return IsStringName ? ResourceKey.FromString(StringName) : ResourceKey.FromId(IntId);
        }
    }

    internal struct ResourceKey : IEquatable<ResourceKey>
    {
        public readonly bool IsString;
        public readonly ushort Id;
        public readonly string Name;

        private ResourceKey(bool isString, ushort id, string name)
        {
            IsString = isString;
            Id = id;
            Name = name;
        }

        public static ResourceKey FromId(ushort id)
        {
            return new ResourceKey(false, id, null);
        }

        public static ResourceKey FromString(string name)
        {
            return new ResourceKey(true, 0, name);
        }

        public bool Equals(ResourceKey other)
        {
            if (IsString != other.IsString) return false;
            return IsString ? string.Equals(Name, other.Name, StringComparison.Ordinal) : (Id == other.Id);
        }

        public override bool Equals(object obj)
        {
            return (obj is ResourceKey) && Equals((ResourceKey)obj);
        }

        public override int GetHashCode()
        {
            return IsString ? (397 ^ (Name != null ? Name.GetHashCode() : 0)) : Id.GetHashCode();
        }

        public override string ToString()
        {
            return IsString ? ("\"" + Name + "\"") : Id.ToString();
        }
    }

    internal struct IconLangKey : IEquatable<IconLangKey>
    {
        public readonly ushort Id;
        public readonly ushort Lang;

        public IconLangKey(ushort id, ushort lang)
        {
            Id = id;
            Lang = lang;
        }

        public bool Equals(IconLangKey other)
        {
            return Id == other.Id && Lang == other.Lang;
        }

        public override bool Equals(object obj)
        {
            return (obj is IconLangKey) && Equals((IconLangKey)obj);
        }

        public override int GetHashCode()
        {
            return (Id << 16) | Lang;
        }
    }

    internal sealed class IconImage
    {
        public byte Width;
        public byte Height;
        public byte ColorCount;
        public byte Reserved;
        public ushort Planes;
        public ushort BitCount;
        public byte[] Data;
    }

    internal sealed class ExistingGroup
    {
        public ResourceKey Key;
        public List<ushort> Languages = new List<ushort>();
        public Dictionary<ushort, List<ushort>> IconIdsByLang = new Dictionary<ushort, List<ushort>>();
    }

    internal static class NativeMethods
    {
        public const uint LOAD_LIBRARY_AS_DATAFILE = 0x00000002;
        public const uint LOAD_LIBRARY_AS_IMAGE_RESOURCE = 0x00000020;

        public const ushort RT_ICON = 3;
        public const ushort RT_STRING = 6;
        public const ushort RT_GROUP_ICON = 14;

        public const int SHCNE_ASSOCCHANGED = 0x08000000;
        public const uint SHCNF_IDLIST = 0x0000;

        [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Unicode)]
        public delegate bool EnumResNameProc(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, IntPtr lParam);

        [UnmanagedFunctionPointer(CallingConvention.Winapi, CharSet = CharSet.Unicode)]
        public delegate bool EnumResLangProc(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, ushort wIDLanguage, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr LoadLibraryExW(string lpLibFileName, IntPtr hFile, uint dwFlags);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool FreeLibrary(IntPtr hModule);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool EnumResourceNamesW(IntPtr hModule, IntPtr lpszType, EnumResNameProc lpEnumFunc, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool EnumResourceLanguagesW(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, EnumResLangProc lpEnumFunc, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr FindResourceExW(IntPtr hModule, IntPtr lpType, IntPtr lpName, ushort wLanguage);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr LoadResource(IntPtr hModule, IntPtr hResInfo);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr LockResource(IntPtr hResData);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint SizeofResource(IntPtr hModule, IntPtr hResInfo);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern IntPtr BeginUpdateResourceW(string pFileName, [MarshalAs(UnmanagedType.Bool)] bool bDeleteExistingResources);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UpdateResourceW(IntPtr hUpdate, IntPtr lpType, IntPtr lpName, ushort wLanguage, byte[] lpData, uint cbData);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UpdateResourceW(IntPtr hUpdate, IntPtr lpType, IntPtr lpName, ushort wLanguage, IntPtr lpData, uint cbData);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EndUpdateResourceW(IntPtr hUpdate, [MarshalAs(UnmanagedType.Bool)] bool fDiscard);

        [DllImport("shell32.dll")]
        public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public static bool IsIntResource(IntPtr ptr)
        {
            ulong val = (ulong)ptr.ToInt64();
            return (val >> 16) == 0;
        }

        public static IntPtr MakeIntResource(ushort id)
        {
            return new IntPtr(id);
        }

        public static ResourceKey ReadResourceKey(IntPtr ptr)
        {
            if (IsIntResource(ptr))
            {
                return ResourceKey.FromId((ushort)(ptr.ToInt64() & 0xFFFF));
            }
            return ResourceKey.FromString(Marshal.PtrToStringUni(ptr));
        }
    }

    internal static class Program
    {
        private static readonly IconMapping[] Mappings = new IconMapping[]
        {
            new IconMapping(0,  "0", "7z",   "icon_0",  "7z.ico"),
            new IconMapping(1,  1,   "zip",  "icon_1",  "zip.ico"),
            new IconMapping(2,  2,   "bz2",  "icon_2",  "bz2.ico"),
            new IconMapping(3,  3,   "rar",  "icon_3",  "rar.ico"),
            new IconMapping(4,  4,   "arj",  "icon_4",  "arj.ico"),
            new IconMapping(5,  5,   "z",    "icon_5",  "z.ico"),
            new IconMapping(6,  6,   "lha",  "icon_6",  "lha.ico"),
            new IconMapping(7,  7,   "cab",  "icon_7",  "cab.ico"),
            new IconMapping(8,  8,   "iso",  "icon_8",  "iso.ico"),
            new IconMapping(9,  9,   "001",  "icon_9",  "001.ico"),
            new IconMapping(10, 10,  "rpm",  "icon_10", "rpm.ico"),
            new IconMapping(11, 11,  "deb",  "icon_11", "deb.ico"),
            new IconMapping(12, 12,  "cpio", "icon_12", "cpio.ico"),
            new IconMapping(13, 13,  "tar",  "icon_13", "tar.ico"),
            new IconMapping(14, 14,  "gz",   "icon_14", "gz.ico"),
            new IconMapping(15, 15,  "wim",  "icon_15", "wim.ico"),
            new IconMapping(16, 16,  "lzh",  "icon_16", "lzh.ico"),
            new IconMapping(17, 17,  "dmg",  "icon_17", "dmg.ico"),
            new IconMapping(18, 18,  "hfs",  "icon_18", "hfs.ico"),
            new IconMapping(19, 19,  "xar",  "icon_19", "xar.ico"),
            new IconMapping(20, 20,  "vhd",  "icon_20", "vhd.ico"),
            new IconMapping(21, 21,  "fat",  "icon_21", "fat.ico"),
            new IconMapping(22, 22,  "ntfs", "icon_22", "ntfs.ico"),
            new IconMapping(23, 23,  "xz",   "icon_23", "xz.ico"),
            new IconMapping(24, 24,  "sqfs", "icon_24", "sq.ico"),
            new IconMapping(25, 25,  "apfs", "icon_25", "apfs.ico"),
            new IconMapping(26, 26,  "zst",  "icon_26", "zst.ico"),
        };

        private static int Main(string[] args)
        {
            bool restore = false;
            bool listOnly = false;
            bool noBackup = false;
            bool noRefresh = false;
            bool noPause = false;
            string explicitPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.Equals(a, "-h", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, "--help", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, "/?", StringComparison.OrdinalIgnoreCase))
                {
                    PrintUsage();
                    return 0;
                }
                else if (string.Equals(a, "-r", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(a, "--restore", StringComparison.OrdinalIgnoreCase))
                {
                    restore = true;
                }
                else if (string.Equals(a, "-l", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(a, "--list", StringComparison.OrdinalIgnoreCase))
                {
                    listOnly = true;
                }
                else if (string.Equals(a, "--no-backup", StringComparison.OrdinalIgnoreCase))
                {
                    noBackup = true;
                }
                else if (string.Equals(a, "--no-refresh", StringComparison.OrdinalIgnoreCase))
                {
                    noRefresh = true;
                }
                else if (string.Equals(a, "--no-pause", StringComparison.OrdinalIgnoreCase))
                {
                    noPause = true;
                }
                else if (a.StartsWith("-", StringComparison.Ordinal))
                {
                    Console.Error.WriteLine("Unknown option: " + a);
                    PrintUsage();
                    return 2;
                }
                else if (explicitPath == null)
                {
                    explicitPath = a;
                }
                else
                {
                    Console.Error.WriteLine("Unexpected extra argument: " + a);
                    PrintUsage();
                    return 2;
                }
            }

            bool pauseAtEnd = (args.Length == 0) && !noPause && !IsInputRedirectedSafe();
            int exitCode = 0;

            try
            {
                string targetPath = ResolveTargetPath(explicitPath);
                if (targetPath == null)
                {
                    Console.Error.WriteLine("Could not find 7z.dll.");
                    Console.Error.WriteLine("Place 7zIconPatcher.exe in the same folder as 7z.dll, or pass the path as an argument.");
                    PrintUsage();
                    exitCode = 1;
                }
                else if (!File.Exists(targetPath))
                {
                    Console.Error.WriteLine("File not found: " + targetPath);
                    exitCode = 1;
                }
                else
                {
                    targetPath = Path.GetFullPath(targetPath);
                    Console.WriteLine("7z.dll Fluent Blue Icon Patcher");
                    Console.WriteLine("Target: " + targetPath);

                    if (restore)
                    {
                        exitCode = RestoreBackup(targetPath, noRefresh);
                    }
                    else if (listOnly)
                    {
                        exitCode = InspectTarget(targetPath);
                    }
                    else
                    {
                        exitCode = PatchTarget(targetPath, noBackup, noRefresh);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                exitCode = 1;
            }

            if (pauseAtEnd)
            {
                Console.WriteLine();
                Console.Write("Press any key to exit...");
                try { Console.ReadKey(true); } catch { }
                Console.WriteLine();
            }

            return exitCode;
        }

        private static bool IsInputRedirectedSafe()
        {
            try { return Console.IsInputRedirected; }
            catch { return true; }
        }

        private static void PrintUsage()
        {
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine("  7zIconPatcher.exe [path\\to\\7z.dll] [options]");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine("  -l, --list       Inspect 7z.dll icon groups and mapping without modifying files");
            Console.WriteLine("  -r, --restore    Restore 7z.dll from 7z.dll.bak and refresh the icon cache");
            Console.WriteLine("  --no-backup      Do not create 7z.dll.bak before patching");
            Console.WriteLine("  --no-refresh     Do not notify Windows Explorer to refresh icons");
            Console.WriteLine("  --no-pause       Exit immediately without waiting for a keypress");
            Console.WriteLine("  -h, --help       Show this help message");
            Console.WriteLine();
            Console.WriteLine("When no path is specified, looks for 7z.dll next to this executable, then in");
            Console.WriteLine("the current working directory.");
        }

        private static string ResolveTargetPath(string explicitPath)
        {
            if (!string.IsNullOrEmpty(explicitPath))
            {
                return explicitPath;
            }

            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string besideExe = Path.Combine(exeDir, "7z.dll");
            if (File.Exists(besideExe))
            {
                return besideExe;
            }

            string inCwd = Path.Combine(Directory.GetCurrentDirectory(), "7z.dll");
            if (File.Exists(inCwd))
            {
                return inCwd;
            }

            return null;
        }

        private static int RestoreBackup(string targetPath, bool noRefresh)
        {
            string bakPath = targetPath + ".bak";
            if (!File.Exists(bakPath))
            {
                Console.Error.WriteLine("Backup file not found: " + bakPath);
                return 1;
            }

            try
            {
                File.Copy(bakPath, targetPath, true);
            }
            catch (UnauthorizedAccessException)
            {
                Console.Error.WriteLine("Access denied while restoring " + targetPath);
                Console.Error.WriteLine("Try running as Administrator.");
                return 1;
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine("Could not overwrite " + targetPath + ": " + ex.Message);
                Console.Error.WriteLine("Close 7-Zip or restart Windows Explorer if 7z.dll is currently in use.");
                return 1;
            }

            Console.WriteLine("Restored from: " + bakPath);
            if (!noRefresh)
            {
                RefreshIconCache();
            }
            return 0;
        }

        private static int InspectTarget(string targetPath)
        {
            string version;
            bool isSigned;
            string typeString;
            Dictionary<int, List<string>> dllTypes;
            Dictionary<ResourceKey, ExistingGroup> groups;
            HashSet<IconLangKey> allIcons;

            ReadPeInfo(targetPath, out version, out isSigned);
            ReadResources(targetPath, out typeString, out groups, out allIcons);
            dllTypes = ParseTypeString(typeString);

            Console.WriteLine("FileVersion: " + (version ?? "(unknown)"));
            Console.WriteLine("Authenticode signature: " + (isSigned ? "present (patching will invalidate signature)" : "none"));
            Console.WriteLine("RT_GROUP_ICON count: " + groups.Count);
            Console.WriteLine("RT_ICON count: " + allIcons.Count);
            if (!string.IsNullOrEmpty(typeString))
            {
                Console.WriteLine("RT_STRING 100: " + typeString);
            }
            Console.WriteLine();
            Console.WriteLine("Group   ID     DLL Types                Embedded Icon     Action");
            Console.WriteLine("------  -----  -----------------------  ----------------  ------");

            for (int i = 0; i < Mappings.Length; i++)
            {
                IconMapping m = Mappings[i];
                List<string> types;
                string typesStr = dllTypes.TryGetValue(m.Index, out types) ? string.Join(", ", types.ToArray()) : "-";
                string iconStr = m.SourceFileName != null ? (m.SourceFileName + " (" + m.Label + ")") : "(missing: " + m.Label + ")";
                bool exists = groups.ContainsKey(m.ToKey());
                string action;
                if (!exists)
                    action = "skip (group missing in DLL)";
                else if (m.ResourceName == null)
                    action = "skip (no icon embedded)";
                else
                    action = "replace";

                Console.WriteLine(string.Format("{0,-6}  {1,-5}  {2,-23}  {3,-16}  {4}",
                    m.Index, m.DisplayId, typesStr, iconStr, action));
            }

            return 0;
        }

        private static int PatchTarget(string targetPath, bool noBackup, bool noRefresh)
        {
            string version;
            bool isSigned;
            ReadPeInfo(targetPath, out version, out isSigned);

            Console.WriteLine("FileVersion: " + (version ?? "(unknown)"));
            if (isSigned)
            {
                Console.WriteLine("Warning: target 7z.dll is digitally signed; patching resources will invalidate its signature.");
            }

            string typeString;
            Dictionary<ResourceKey, ExistingGroup> groups;
            HashSet<IconLangKey> allIcons;
            ReadResources(targetPath, out typeString, out groups, out allIcons);

            if (groups.Count == 0)
            {
                Console.Error.WriteLine("No RT_GROUP_ICON resources found in target file. Is this a valid 7z.dll?");
                return 1;
            }

            Dictionary<int, List<string>> dllTypes = ParseTypeString(typeString);

            // Determine which groups will be replaced and validate embedded icons.
            List<IconMapping> toReplace = new List<IconMapping>();
            HashSet<ResourceKey> replacedGroupKeys = new HashSet<ResourceKey>();
            List<string> skipped = new List<string>();

            for (int i = 0; i < Mappings.Length; i++)
            {
                IconMapping m = Mappings[i];
                ResourceKey key = m.ToKey();
                if (!groups.ContainsKey(key))
                {
                    skipped.Add(string.Format("group {0} ({1}): not present in target DLL", m.DisplayId, m.Label));
                    continue;
                }
                if (m.ResourceName == null)
                {
                    skipped.Add(string.Format("group {0} ({1}): no embedded icon (kept original)", m.DisplayId, m.Label));
                    continue;
                }
                toReplace.Add(m);
                replacedGroupKeys.Add(key);
            }

            if (toReplace.Count == 0)
            {
                Console.Error.WriteLine("No matching icon groups found to replace.");
                return 1;
            }

            // Collect icon entries owned by untouched groups and orphans so we never overwrite or delete them.
            HashSet<IconLangKey> protectedIconKeys = new HashSet<IconLangKey>();
            HashSet<ushort> protectedIconIds = new HashSet<ushort>();
            HashSet<IconLangKey> allReferencedKeys = new HashSet<IconLangKey>();
            HashSet<IconLangKey> replacedOldKeys = new HashSet<IconLangKey>();

            foreach (KeyValuePair<ResourceKey, ExistingGroup> kv in groups)
            {
                bool isReplaced = replacedGroupKeys.Contains(kv.Key);
                foreach (KeyValuePair<ushort, List<ushort>> langKv in kv.Value.IconIdsByLang)
                {
                    ushort lang = langKv.Key;
                    for (int i = 0; i < langKv.Value.Count; i++)
                    {
                        ushort iconId = langKv.Value[i];
                        IconLangKey ilk = new IconLangKey(iconId, lang);
                        allReferencedKeys.Add(ilk);
                        if (isReplaced)
                        {
                            replacedOldKeys.Add(ilk);
                        }
                        else
                        {
                            protectedIconKeys.Add(ilk);
                            protectedIconIds.Add(iconId);
                        }
                    }
                }
            }

            // Any RT_ICON not referenced by any group is also left untouched.
            foreach (IconLangKey ilk in allIcons)
            {
                if (!allReferencedKeys.Contains(ilk))
                {
                    protectedIconKeys.Add(ilk);
                    protectedIconIds.Add(ilk.Id);
                }
            }

            replacedOldKeys.ExceptWith(protectedIconKeys);

            // Load embedded .ico files before touching the filesystem.
            Dictionary<int, List<IconImage>> parsedIcons = new Dictionary<int, List<IconImage>>();
            for (int i = 0; i < toReplace.Count; i++)
            {
                IconMapping m = toReplace[i];
                byte[] icoBytes = LoadEmbeddedResource(m.ResourceName);
                parsedIcons[m.Index] = ParseIco(icoBytes, m.SourceFileName);
            }

            // Work on a temporary copy in the same directory so the original is never left corrupted on error.
            string targetDir = Path.GetDirectoryName(targetPath);
            string tempPath = Path.Combine(targetDir, Path.GetFileName(targetPath) + ".patching." + Process.GetCurrentProcess().Id + ".tmp");

            try
            {
                File.Copy(targetPath, tempPath, true);
                ApplyUpdates(tempPath, toReplace, groups, parsedIcons, protectedIconIds, replacedOldKeys);

                // Quick sanity verification on the patched temp file.
                string verifyTypeString;
                Dictionary<ResourceKey, ExistingGroup> verifyGroups;
                HashSet<IconLangKey> verifyIcons;
                ReadResources(tempPath, out verifyTypeString, out verifyGroups, out verifyIcons);
                if (verifyGroups.Count != groups.Count)
                {
                    throw new InvalidOperationException(string.Format(
                        "Verification failed: expected {0} RT_GROUP_ICON entries, found {1}.",
                        groups.Count, verifyGroups.Count));
                }

                // Create backup once (never overwrite an existing clean .bak).
                string bakPath = targetPath + ".bak";
                if (!noBackup)
                {
                    if (!File.Exists(bakPath))
                    {
                        File.Copy(targetPath, bakPath, false);
                        Console.WriteLine("Backup created: " + bakPath);
                    }
                    else
                    {
                        Console.WriteLine("Backup kept: " + bakPath);
                    }
                }

                // Replace target DLL.
                try
                {
                    File.Replace(tempPath, targetPath, null);
                }
                catch (IOException)
                {
                    File.Copy(tempPath, targetPath, true);
                    File.Delete(tempPath);
                }
            }
            catch (UnauthorizedAccessException)
            {
                Console.Error.WriteLine("Access denied while updating " + targetPath);
                Console.Error.WriteLine("Try running as Administrator.");
                return 1;
            }
            catch (IOException ex)
            {
                Console.Error.WriteLine("Could not write " + targetPath + ": " + ex.Message);
                Console.Error.WriteLine("Close 7-Zip or restart Windows Explorer if 7z.dll is currently in use.");
                return 1;
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }
            }

            Console.WriteLine(string.Format("Patched {0}/{1} icon groups successfully.", toReplace.Count, Mappings.Length));

            // Warn if any replaced group differs from RT_STRING 100 in target DLL.
            for (int i = 0; i < toReplace.Count; i++)
            {
                IconMapping m = toReplace[i];
                List<string> types;
                if (dllTypes.TryGetValue(m.Index, out types) && types.Count > 0)
                {
                    bool labelMatches = false;
                    for (int j = 0; j < types.Count; j++)
                    {
                        if (string.Equals(types[j], m.Label, StringComparison.OrdinalIgnoreCase) ||
                            (m.Label == "sqfs" && string.Equals(types[j], "squashfs", StringComparison.OrdinalIgnoreCase)))
                        {
                            labelMatches = true;
                            break;
                        }
                    }
                    if (!labelMatches)
                    {
                        Console.WriteLine(string.Format("Note: group {0} is assigned {1} to {2} (DLL RT_STRING 100 lists: {3}).",
                            m.DisplayId, m.SourceFileName, m.Label, string.Join(", ", types.ToArray())));
                    }
                }
            }

            for (int i = 0; i < skipped.Count; i++)
            {
                Console.WriteLine("Skipped " + skipped[i]);
            }

            if (!noRefresh)
            {
                RefreshIconCache();
            }

            return 0;
        }

        private static void ApplyUpdates(
            string dllPath,
            List<IconMapping> toReplace,
            Dictionary<ResourceKey, ExistingGroup> groups,
            Dictionary<int, List<IconImage>> parsedIcons,
            HashSet<ushort> protectedIconIds,
            HashSet<IconLangKey> replacedOldKeys)
        {
            IntPtr hUpdate = NativeMethods.BeginUpdateResourceW(dllPath, false);
            if (hUpdate == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "BeginUpdateResourceW failed");
            }

            bool discard = true;
            try
            {
                HashSet<ushort> usedIds = new HashSet<ushort>(protectedIconIds);
                HashSet<IconLangKey> writtenIconKeys = new HashSet<IconLangKey>();
                ushort nextCandidateId = 1;

                for (int i = 0; i < toReplace.Count; i++)
                {
                    IconMapping m = toReplace[i];
                    ExistingGroup eg = groups[m.ToKey()];
                    List<IconImage> images = parsedIcons[m.Index];

                    for (int li = 0; li < eg.Languages.Count; li++)
                    {
                        ushort lang = eg.Languages[li];
                        byte[] groupBytes = new byte[6 + images.Count * 14];
                        groupBytes[0] = 0;
                        groupBytes[1] = 0;
                        groupBytes[2] = 1;
                        groupBytes[3] = 0;
                        WriteUInt16LE(groupBytes, 4, (ushort)images.Count);

                        for (int j = 0; j < images.Count; j++)
                        {
                            IconImage img = images[j];
                            while (nextCandidateId < ushort.MaxValue && usedIds.Contains(nextCandidateId))
                            {
                                nextCandidateId++;
                            }
                            if (usedIds.Contains(nextCandidateId))
                            {
                                throw new InvalidOperationException("Exhausted RT_ICON resource IDs.");
                            }
                            ushort iconId = nextCandidateId;
                            usedIds.Add(iconId);
                            nextCandidateId++;

                            if (!NativeMethods.UpdateResourceW(
                                hUpdate,
                                NativeMethods.MakeIntResource(NativeMethods.RT_ICON),
                                NativeMethods.MakeIntResource(iconId),
                                lang,
                                img.Data,
                                (uint)img.Data.Length))
                            {
                                throw new Win32Exception(Marshal.GetLastWin32Error(),
                                    "UpdateResourceW(RT_ICON) failed for ID " + iconId);
                            }
                            writtenIconKeys.Add(new IconLangKey(iconId, lang));

                            int off = 6 + j * 14;
                            groupBytes[off + 0] = img.Width;
                            groupBytes[off + 1] = img.Height;
                            groupBytes[off + 2] = img.ColorCount;
                            groupBytes[off + 3] = img.Reserved;
                            WriteUInt16LE(groupBytes, off + 4, img.Planes);
                            WriteUInt16LE(groupBytes, off + 6, img.BitCount);
                            WriteUInt32LE(groupBytes, off + 8, (uint)img.Data.Length);
                            WriteUInt16LE(groupBytes, off + 12, iconId);
                        }

                        IntPtr namePtr = IntPtr.Zero;
                        try
                        {
                            namePtr = m.IsStringName
                                ? Marshal.StringToHGlobalUni(m.StringName)
                                : NativeMethods.MakeIntResource(m.IntId);

                            if (!NativeMethods.UpdateResourceW(
                                hUpdate,
                                NativeMethods.MakeIntResource(NativeMethods.RT_GROUP_ICON),
                                namePtr,
                                lang,
                                groupBytes,
                                (uint)groupBytes.Length))
                            {
                                throw new Win32Exception(Marshal.GetLastWin32Error(),
                                    "UpdateResourceW(RT_GROUP_ICON) failed for group " + m.DisplayId);
                            }
                        }
                        finally
                        {
                            if (m.IsStringName && namePtr != IntPtr.Zero)
                            {
                                Marshal.FreeHGlobal(namePtr);
                            }
                        }
                    }
                }

                // Remove old RT_ICON entries that belonged exclusively to replaced groups and were not overwritten.
                foreach (IconLangKey oldKey in replacedOldKeys)
                {
                    if (!writtenIconKeys.Contains(oldKey))
                    {
                        if (!NativeMethods.UpdateResourceW(
                            hUpdate,
                            NativeMethods.MakeIntResource(NativeMethods.RT_ICON),
                            NativeMethods.MakeIntResource(oldKey.Id),
                            oldKey.Lang,
                            IntPtr.Zero,
                            0))
                        {
                            throw new Win32Exception(Marshal.GetLastWin32Error(),
                                "Failed deleting obsolete RT_ICON ID " + oldKey.Id);
                        }
                    }
                }

                discard = false;
            }
            finally
            {
                if (!NativeMethods.EndUpdateResourceW(hUpdate, discard) && !discard)
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "EndUpdateResourceW failed");
                }
            }
        }

        private static byte[] LoadEmbeddedResource(string resourceName)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null)
                {
                    throw new InvalidOperationException("Missing embedded resource: " + resourceName);
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        private static List<IconImage> ParseIco(byte[] bytes, string sourceName)
        {
            if (bytes.Length < 6)
                throw new InvalidDataException("Invalid ICO (too short): " + sourceName);

            ushort reserved = ReadUInt16LE(bytes, 0);
            ushort type = ReadUInt16LE(bytes, 2);
            ushort count = ReadUInt16LE(bytes, 4);

            if (reserved != 0 || type != 1 || count == 0)
                throw new InvalidDataException("Invalid ICO header: " + sourceName);

            if (bytes.Length < 6 + count * 16)
                throw new InvalidDataException("Truncated ICO directory: " + sourceName);

            List<IconImage> result = new List<IconImage>(count);
            for (int i = 0; i < count; i++)
            {
                int off = 6 + i * 16;
                uint size = ReadUInt32LE(bytes, off + 8);
                uint imgOffset = ReadUInt32LE(bytes, off + 12);

                if (size == 0 || (long)imgOffset + size > bytes.Length)
                    throw new InvalidDataException(string.Format("Invalid image bounds in {0} entry {1}", sourceName, i));

                byte[] imgData = new byte[size];
                Buffer.BlockCopy(bytes, (int)imgOffset, imgData, 0, (int)size);

                IconImage img = new IconImage();
                img.Width = bytes[off + 0];
                img.Height = bytes[off + 1];
                img.ColorCount = bytes[off + 2];
                img.Reserved = bytes[off + 3];
                img.Planes = ReadUInt16LE(bytes, off + 4);
                img.BitCount = ReadUInt16LE(bytes, off + 6);
                img.Data = imgData;
                result.Add(img);
            }

            return result;
        }

        private static void ReadResources(
            string dllPath,
            out string typeString,
            out Dictionary<ResourceKey, ExistingGroup> groups,
            out HashSet<IconLangKey> allIcons)
        {
            typeString = null;
            groups = new Dictionary<ResourceKey, ExistingGroup>();
            allIcons = new HashSet<IconLangKey>();

            IntPtr hMod = NativeMethods.LoadLibraryExW(
                dllPath,
                IntPtr.Zero,
                NativeMethods.LOAD_LIBRARY_AS_DATAFILE | NativeMethods.LOAD_LIBRARY_AS_IMAGE_RESOURCE);
            if (hMod == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "LoadLibraryExW failed for " + dllPath);
            }

            try
            {
                typeString = ReadStringResource(hMod, 100);

                // Enumerate all RT_ICON entries.
                List<ResourceKey> iconNames = EnumResourceKeys(hMod, NativeMethods.RT_ICON);
                for (int i = 0; i < iconNames.Count; i++)
                {
                    if (!iconNames[i].IsString)
                    {
                        List<ushort> langs = EnumResourceLangs(hMod, NativeMethods.RT_ICON, iconNames[i]);
                        for (int j = 0; j < langs.Count; j++)
                        {
                            allIcons.Add(new IconLangKey(iconNames[i].Id, langs[j]));
                        }
                    }
                }

                // Enumerate all RT_GROUP_ICON entries and referenced RT_ICON IDs.
                List<ResourceKey> groupNames = EnumResourceKeys(hMod, NativeMethods.RT_GROUP_ICON);
                for (int i = 0; i < groupNames.Count; i++)
                {
                    ResourceKey gk = groupNames[i];
                    List<ushort> langs = EnumResourceLangs(hMod, NativeMethods.RT_GROUP_ICON, gk);
                    if (langs.Count == 0) continue;

                    ExistingGroup eg = new ExistingGroup();
                    eg.Key = gk;
                    for (int j = 0; j < langs.Count; j++)
                    {
                        ushort lang = langs[j];
                        eg.Languages.Add(lang);
                        byte[] grpData = ReadRawResource(hMod, NativeMethods.RT_GROUP_ICON, gk, lang);
                        eg.IconIdsByLang[lang] = ParseGroupIconIds(grpData);
                    }
                    groups[gk] = eg;
                }
            }
            finally
            {
                NativeMethods.FreeLibrary(hMod);
            }
        }

        private static List<ResourceKey> EnumResourceKeys(IntPtr hMod, ushort resType)
        {
            List<ResourceKey> keys = new List<ResourceKey>();
            NativeMethods.EnumResNameProc cb = delegate(IntPtr mod, IntPtr type, IntPtr name, IntPtr lParam)
            {
                keys.Add(NativeMethods.ReadResourceKey(name));
                return true;
            };
            NativeMethods.EnumResourceNamesW(hMod, NativeMethods.MakeIntResource(resType), cb, IntPtr.Zero);
            GC.KeepAlive(cb);
            return keys;
        }

        private static List<ushort> EnumResourceLangs(IntPtr hMod, ushort resType, ResourceKey name)
        {
            List<ushort> langs = new List<ushort>();
            NativeMethods.EnumResLangProc cb = delegate(IntPtr mod, IntPtr type, IntPtr n, ushort lang, IntPtr lParam)
            {
                langs.Add(lang);
                return true;
            };

            IntPtr namePtr = IntPtr.Zero;
            try
            {
                namePtr = name.IsString ? Marshal.StringToHGlobalUni(name.Name) : NativeMethods.MakeIntResource(name.Id);
                NativeMethods.EnumResourceLanguagesW(hMod, NativeMethods.MakeIntResource(resType), namePtr, cb, IntPtr.Zero);
            }
            finally
            {
                if (name.IsString && namePtr != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(namePtr);
                }
            }

            GC.KeepAlive(cb);
            return langs;
        }

        private static byte[] ReadRawResource(IntPtr hMod, ushort resType, ResourceKey name, ushort lang)
        {
            IntPtr namePtr = IntPtr.Zero;
            try
            {
                namePtr = name.IsString ? Marshal.StringToHGlobalUni(name.Name) : NativeMethods.MakeIntResource(name.Id);
                IntPtr hRes = NativeMethods.FindResourceExW(hMod, NativeMethods.MakeIntResource(resType), namePtr, lang);
                if (hRes == IntPtr.Zero) return null;
                uint size = NativeMethods.SizeofResource(hMod, hRes);
                if (size == 0) return new byte[0];
                IntPtr hData = NativeMethods.LoadResource(hMod, hRes);
                if (hData == IntPtr.Zero) return null;
                IntPtr pData = NativeMethods.LockResource(hData);
                if (pData == IntPtr.Zero) return null;

                byte[] buf = new byte[size];
                Marshal.Copy(pData, buf, 0, (int)size);
                return buf;
            }
            finally
            {
                if (name.IsString && namePtr != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(namePtr);
                }
            }
        }

        private static string ReadStringResource(IntPtr hMod, int stringId)
        {
            ushort blockId = (ushort)((stringId / 16) + 1);
            int indexInBlock = stringId % 16;
            ResourceKey blockKey = ResourceKey.FromId(blockId);
            List<ushort> langs = EnumResourceLangs(hMod, NativeMethods.RT_STRING, blockKey);
            if (langs.Count == 0) return null;

            byte[] data = ReadRawResource(hMod, NativeMethods.RT_STRING, blockKey, langs[0]);
            if (data == null) return null;

            int pos = 0;
            for (int i = 0; i <= indexInBlock; i++)
            {
                if (pos + 2 > data.Length) return null;
                ushort len = ReadUInt16LE(data, pos);
                pos += 2;
                int byteLen = len * 2;
                if (pos + byteLen > data.Length) return null;
                if (i == indexInBlock)
                {
                    return len == 0 ? null : Encoding.Unicode.GetString(data, pos, byteLen);
                }
                pos += byteLen;
            }

            return null;
        }

        private static List<ushort> ParseGroupIconIds(byte[] data)
        {
            List<ushort> ids = new List<ushort>();
            if (data == null || data.Length < 6) return ids;
            ushort count = ReadUInt16LE(data, 4);
            for (int i = 0; i < count; i++)
            {
                int off = 6 + i * 14;
                if (off + 14 > data.Length) break;
                ids.Add(ReadUInt16LE(data, off + 12));
            }
            return ids;
        }

        private static Dictionary<int, List<string>> ParseTypeString(string typeString)
        {
            Dictionary<int, List<string>> map = new Dictionary<int, List<string>>();
            if (string.IsNullOrEmpty(typeString)) return map;

            string[] tokens = typeString.Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                int colon = tokens[i].IndexOf(':');
                if (colon <= 0 || colon == tokens[i].Length - 1) continue;
                string ext = tokens[i].Substring(0, colon);
                int idx;
                if (int.TryParse(tokens[i].Substring(colon + 1), out idx))
                {
                    List<string> list;
                    if (!map.TryGetValue(idx, out list))
                    {
                        list = new List<string>();
                        map[idx] = list;
                    }
                    list.Add(ext);
                }
            }
            return map;
        }

        private static void ReadPeInfo(string dllPath, out string fileVersion, out bool isSigned)
        {
            fileVersion = null;
            isSigned = false;

            try
            {
                FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(dllPath);
                fileVersion = fvi.FileVersion;
            }
            catch { }

            try
            {
                using (FileStream fs = new FileStream(dllPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (BinaryReader br = new BinaryReader(fs))
                {
                    if (fs.Length < 64) return;
                    if (br.ReadUInt16() != 0x5A4D) return; // MZ
                    fs.Seek(0x3C, SeekOrigin.Begin);
                    uint peOffset = br.ReadUInt32();
                    if (peOffset + 24 > fs.Length) return;
                    fs.Seek(peOffset, SeekOrigin.Begin);
                    if (br.ReadUInt32() != 0x00004550) return; // PE\0\0
                    fs.Seek(peOffset + 24, SeekOrigin.Begin);
                    ushort magic = br.ReadUInt16();
                    int secDirOffset;
                    if (magic == 0x010B) // PE32
                        secDirOffset = (int)(peOffset + 24 + 96 + 4 * 8);
                    else if (magic == 0x020B) // PE32+
                        secDirOffset = (int)(peOffset + 24 + 112 + 4 * 8);
                    else
                        return;

                    if (secDirOffset + 8 > fs.Length) return;
                    fs.Seek(secDirOffset, SeekOrigin.Begin);
                    uint va = br.ReadUInt32();
                    uint size = br.ReadUInt32();
                    isSigned = (va != 0 && size != 0);
                }
            }
            catch { }
        }

        private static void RefreshIconCache()
        {
            try
            {
                NativeMethods.SHChangeNotify(NativeMethods.SHCNE_ASSOCCHANGED, NativeMethods.SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
            }
            catch { }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("ie4uinit.exe", "-show");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                using (Process p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(3000);
                }
            }
            catch { }

            Console.WriteLine("Refreshed Windows shell icon cache.");
        }

        private static ushort ReadUInt16LE(byte[] buf, int off)
        {
            return (ushort)(buf[off] | (buf[off + 1] << 8));
        }

        private static uint ReadUInt32LE(byte[] buf, int off)
        {
            return (uint)(buf[off] | (buf[off + 1] << 8) | (buf[off + 2] << 16) | (buf[off + 3] << 24));
        }

        private static void WriteUInt16LE(byte[] buf, int off, ushort value)
        {
            buf[off] = (byte)(value & 0xFF);
            buf[off + 1] = (byte)((value >> 8) & 0xFF);
        }

        private static void WriteUInt32LE(byte[] buf, int off, uint value)
        {
            buf[off] = (byte)(value & 0xFF);
            buf[off + 1] = (byte)((value >> 8) & 0xFF);
            buf[off + 2] = (byte)((value >> 16) & 0xFF);
            buf[off + 3] = (byte)((value >> 24) & 0xFF);
        }
    }
}
