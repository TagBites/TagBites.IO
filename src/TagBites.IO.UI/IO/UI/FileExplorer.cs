using System.Collections.Generic;
using System.Linq;
using TagBites.IO.UI.ViewModels;
using TagBites.UI;

namespace TagBites.IO.UI
{
    public static class FileExplorer
    {
        public static DirectoryLink SelectDirectory(DirectoryLink root) => (DirectoryLink)SelectCore(root, false, false).FirstOrDefault();
        public static DirectoryLink SelectDirectory(VirtualFileExplorer explorer) => (DirectoryLink)SelectCore(explorer, false, false).FirstOrDefault();
        public static IList<DirectoryLink> SelectDirectories(DirectoryLink root) => SelectCore(root, false, true).Cast<DirectoryLink>().ToList();
        public static IList<DirectoryLink> SelectDirectories(VirtualFileExplorer explorer) => SelectCore(explorer, false, true).Cast<DirectoryLink>().ToList();

        public static FileLink SelectFile(DirectoryLink root) => (FileLink)SelectCore(root, true, false).FirstOrDefault();
        public static FileLink SelectFile(VirtualFileExplorer explorer) => (FileLink)SelectCore(explorer, true, false).FirstOrDefault();
        public static IList<FileLink> SelectFiles(DirectoryLink root) => SelectCore(root, true, true).Cast<FileLink>().ToList();
        public static IList<FileLink> SelectFiles(VirtualFileExplorer explorer) => SelectCore(explorer, true, true).Cast<FileLink>().ToList();

        private static IList<FileSystemStructureLink> SelectCore(DirectoryLink root, bool selectFileMode, bool selectManyMode)
        {
            var explorer = new VirtualFileExplorer();
            explorer.Root = new VirtualFileExplorerNode(root);
            explorer.ShowRoot = true;

            return SelectCore(explorer, selectFileMode, selectManyMode);
        }
        private static IList<FileSystemStructureLink> SelectCore(VirtualFileExplorer explorer, bool selectFileMode, bool selectManyMode)
        {
            var vm = (selectManyMode ? new SelectLinksViewModel() : new SelectLinkViewModel());
            vm.Root = explorer.Root;
            vm.SelectFileMode = selectFileMode;
            vm.SelectManyMode = selectManyMode;

            UIManager.ShowWindowAsync(vm);
            // TODO add await

            return vm.SelectedNodes?.Select(x => x.Link).ToArray() ?? new FileSystemStructureLink[0];
        }
    }
}
