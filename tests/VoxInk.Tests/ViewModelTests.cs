using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace VoxInk;

[TestClass]
public sealed class ViewModelTests
{
    [TestMethod]
    public void LatestTranscriptKeepsBothVersions()
    {
        var vm = new MainViewModel();
        vm.SetTranscript("3 点 247。", true, true);
        Assert.AreEqual("3 点 247。", vm.RawResult);
        Assert.AreEqual("3.247。", vm.Result);
        vm.SetTranscript("三十八棵树", false, false);
        Assert.AreEqual("三十八棵树", vm.RawResult);
        Assert.AreEqual(vm.RawResult, vm.Result);
    }

    [TestMethod]
    public void PauseAndResume()
    {
        var vm = new MainViewModel();
        var plan = new DownloadPlan(false, new() { [new Asset("sample", "", 100)] = 81 });
        vm.SetProgress(plan, 19, true);
        Assert.IsTrue(vm.Paused);
        Assert.AreEqual($"{19:F1}%", vm.Percentage);
        vm.SetProgress(plan, 20, false);
        Assert.IsFalse(vm.Paused);
        Assert.AreEqual(20d, vm.Progress);
    }

    [TestMethod]
    public void ShortcutChangesRequireSave()
    {
        Shortcut? applied = null;
        var vm = new SettingsViewModel();
        vm.Load(new Shortcut(2, 119), key => applied = key);
        Assert.IsFalse(vm.SaveCommand.CanExecute(null));
        vm.RestoreCommand.Execute(null);
        Assert.IsNull(applied);
        Assert.IsFalse(vm.CanModify);
        Assert.IsTrue(vm.SaveCommand.CanExecute(null));
        vm.SaveCommand.Execute(null);
        Assert.AreEqual(Shortcut.Default, applied);
        Assert.IsFalse(vm.SaveCommand.CanExecute(null));
    }
}
