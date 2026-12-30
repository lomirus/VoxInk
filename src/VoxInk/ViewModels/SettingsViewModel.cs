using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace VoxInk;

internal sealed partial class SettingsViewModel : ObservableObject
{
    private Shortcut saved = Shortcut.Default;
    private Action<Shortcut>? apply;

    public string[] Keys { get; } = Shortcut.Keys.Select(Shortcut.KeyName).ToArray();
    public System.Collections.ObjectModel.ObservableCollection<string> Modifiers { get; } =
        [Strings.None, .. Shortcut.Prefix.Skip(1)];

    internal void RefreshLanguage()
    {
        var selected = ModifierIndex;
        Modifiers[0] = Strings.None;
        ModifierIndex = selected;
        Update();
    }
    [ObservableProperty] public partial int KeyIndex { get; set; }
    [ObservableProperty] public partial int ModifierIndex { get; set; }
    [ObservableProperty] public partial string Feedback { get; set; } = "";
    public bool CanModify => KeyIndex > 0;

    public void Load(Shortcut shortcut, Action<Shortcut> save)
    {
        saved = shortcut;
        apply = save;
        KeyIndex = Array.IndexOf(Shortcut.Keys, shortcut.Key);
        ModifierIndex = (int)shortcut.Modifiers;
        Update();
    }

    private Shortcut Selection => new((uint)ModifierIndex, Shortcut.Keys[KeyIndex]);
    private bool HasSelection => KeyIndex >= 0 && ModifierIndex >= 0;
    private bool CanSave() => HasSelection && Selection.Valid && Selection != saved;

    partial void OnKeyIndexChanged(int value)
    {
        if (value == 0) ModifierIndex = 0;
        OnPropertyChanged(nameof(CanModify));
        Update();
    }

    partial void OnModifierIndexChanged(int value) => Update();

    private void Update()
    {
        SaveCommand.NotifyCanExecuteChanged();
        if (!HasSelection) return;
        var next = Selection;
        Feedback = !next.Valid ? Strings.InvalidShortcut : next.Caps ?
            Strings.CapsHint : string.Format(Strings.ShortcutPreview, next.Label);
    }

    [RelayCommand]
    private void Restore() => KeyIndex = 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save()
    {
        try
        {
            var next = Selection;
            apply!(next);
            saved = next;
            SaveCommand.NotifyCanExecuteChanged();
            Feedback = string.Format(Strings.ShortcutSaved, saved.Label);
        }
        catch (Exception ex) { Feedback = ex.Message; }
    }
}
