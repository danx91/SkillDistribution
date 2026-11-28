using SkillDistribution.Features.Config;
using SPTarkov.Server.Core.Models.Enums;
using System.Globalization;
using System.Numerics;

namespace SkillDistribution.Web;

public abstract class EditorField
{
    public abstract bool Changed { get; }
    public abstract bool IsDefault { get; }
    public virtual bool Valid => true;
    public abstract void Discard();
    public abstract void LoadDefault();
}

public sealed class ChoiceField<T>(T saved, T defaultValue) : EditorField where T : struct
{
    private readonly T _saved = saved;
    public T Value { get; set; } = saved;
    public override bool Changed => !Value.Equals(_saved);
    public override bool IsDefault => Value.Equals(defaultValue);
    public override void Discard() => Value = _saved;
    public override void LoadDefault() => Value = defaultValue;
}

// Keep the actual input text so that invalid and unfinished edits survive tab changes.
public sealed class NumberField<T>(T saved, T defaultValue, T minimum) : EditorField where T : struct, INumber<T>
{
    private readonly T _saved = saved;
    public string Text { get; private set; } = saved.ToString(null, CultureInfo.InvariantCulture);
    public T Value { get; private set; } = saved;
    private bool _valid = true;
    public override bool Valid => _valid;
    public override bool Changed => !Valid || Value != _saved;
    public override bool IsDefault => Valid && Value == defaultValue;
    public bool HasExplicitEdit { get; private set; }

    public void Edit(string? text)
    {
        Text = text ?? string.Empty;
        var style = typeof(T) == typeof(int) ? NumberStyles.Integer : NumberStyles.Float;
        _valid = T.TryParse(Text, style, CultureInfo.InvariantCulture, out var value) && T.IsFinite(value) && value >= minimum;
        if (Valid)
        {
            HasExplicitEdit |= value != _saved;
            Value = value;
        }
    }

    public override void Discard()
    {
        Edit(_saved.ToString(null, CultureInfo.InvariantCulture));
        HasExplicitEdit = false;
    }

    public override void LoadDefault() => Edit(defaultValue.ToString(null, CultureInfo.InvariantCulture));
}

public sealed class SkillMultiplierRow(string id, float? source, float? destination, bool isNew = false) : EditorField
{
    public string Id { get; } = id;
    public bool IsNew { get; } = isNew;
    public NumberField<float> Source { get; } = new(source ?? 1f, 1f, 0f);
    public NumberField<float> Destination { get; } = new(destination ?? 1f, 1f, 0f);
    public override bool Changed => IsNew || Source.Changed || Destination.Changed;
    public override bool Valid => Source.Valid && Destination.Valid;
    public override bool IsDefault => Source.IsDefault && Destination.IsDefault;

    public override void Discard()
    {
        Source.Discard();
        Destination.Discard();
    }

    public override void LoadDefault()
    {
        Source.LoadDefault();
        Destination.LoadDefault();
    }

    internal void WriteTo(SkillDistributionConfig config)
    {
        if (IsNew || source.HasValue || Source.HasExplicitEdit)
            config.SkillSourceMultipliers.Add(Id, Source.Value);
        if (IsNew || destination.HasValue || Destination.HasExplicitEdit)
            config.SkillDestinationMultipliers.Add(Id, Destination.Value);
    }
}

public sealed class ConfigEditor
{
    // Entries in the stock SPT 4.1 client's SkillManager.DisplayList with Skill.Locked == false.
    private static readonly SkillTypes[] UnlockedDisplaySkills = [
        SkillTypes.Endurance, SkillTypes.Strength, SkillTypes.Vitality, SkillTypes.Health,
        SkillTypes.StressResistance, SkillTypes.Metabolism, SkillTypes.Immunity, SkillTypes.Perception,
        SkillTypes.Intellect, SkillTypes.Attention, SkillTypes.Charisma, SkillTypes.Pistol, SkillTypes.Revolver,
        SkillTypes.SMG, SkillTypes.Assault, SkillTypes.Shotgun, SkillTypes.Sniper, SkillTypes.LMG, SkillTypes.HMG,
        SkillTypes.Launcher, SkillTypes.AttachedLauncher, SkillTypes.Throwing, SkillTypes.Melee, SkillTypes.DMR,
        SkillTypes.AimDrills, SkillTypes.TroubleShooting, SkillTypes.Surgery, SkillTypes.CovertMovement,
        SkillTypes.Search, SkillTypes.MagDrills, SkillTypes.LightVests, SkillTypes.HeavyVests, SkillTypes.WeaponTreatment,
        SkillTypes.Crafting, SkillTypes.HideoutManagement
    ];
    private static readonly string[] KnownSkills = Enum.GetNames<SkillTypes>()
        .Where(id => !id.StartsWith("Bot", StringComparison.OrdinalIgnoreCase))
        .Order(StringComparer.OrdinalIgnoreCase).ToArray();
    private readonly List<SkillMultiplierRow> _skills;
    private readonly EditorField[] _generalFields;

    public ChoiceField<EDistributionMode> DistributionMode { get; }
    public ChoiceField<ESameCategoryMode> SameCategory { get; }
    public NumberField<int> SkillsCount { get; }
    public ChoiceField<bool> AllowGym { get; }
    public ChoiceField<bool> UseBonuses { get; }
    public ChoiceField<bool> UseEffectiveness { get; }
    public ChoiceField<bool> CauseFatigue { get; }
    public NumberField<float> XpMultiplier { get; }
    public NumberField<float> GymMultiplier { get; }
    public ChoiceField<bool> EnableMultipliers { get; }
    public IReadOnlyList<SkillMultiplierRow> Skills => _skills;
    public IEnumerable<EditorField> Fields => _generalFields.Concat(_skills);

    public ConfigEditor(SkillDistributionConfig saved)
    {
        var defaults = new SkillDistributionConfig();
        DistributionMode = new(saved.DistributionMode, defaults.DistributionMode);
        SkillsCount = new(saved.SkillsCount, defaults.SkillsCount, 1);
        SameCategory = new(saved.SameCategory, defaults.SameCategory);
        AllowGym = new(saved.AllowGym, defaults.AllowGym);
        UseBonuses = new(saved.UseBonuses, defaults.UseBonuses);
        UseEffectiveness = new(saved.UseEffectiveness, defaults.UseEffectiveness);
        CauseFatigue = new(saved.CauseFatigue, defaults.CauseFatigue);
        XpMultiplier = new(saved.XpMultiplier, defaults.XpMultiplier, 0f);
        GymMultiplier = new(saved.GymMultiplier, defaults.GymMultiplier, 0f);
        EnableMultipliers = new(saved.EnableMultipliers, defaults.EnableMultipliers);

        var sources = new Dictionary<string, float>(saved.SkillSourceMultipliers, StringComparer.OrdinalIgnoreCase);
        var destinations = new Dictionary<string, float>(saved.SkillDestinationMultipliers, StringComparer.OrdinalIgnoreCase);
        _skills = UnlockedDisplaySkills.Select(skill => skill.ToString())
            .Concat(sources.Keys).Concat(destinations.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(id => new SkillMultiplierRow(id,
                sources.TryGetValue(id, out var source) ? source : null,
                destinations.TryGetValue(id, out var destination) ? destination : null))
            .ToList();
        _generalFields = [
            DistributionMode, SkillsCount, SameCategory, AllowGym, UseBonuses, UseEffectiveness,
            CauseFatigue, XpMultiplier, GymMultiplier, EnableMultipliers
        ];
    }

    public bool CanAddSkill(string? name)
    {
        var id = name?.Trim();
        return !string.IsNullOrEmpty(id) && !_skills.Any(row => string.Equals(row.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public IEnumerable<string> SuggestSkills(string? text) => KnownSkills
        .Where(id => id.Contains(text?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase) && CanAddSkill(id));

    public SkillMultiplierRow? AddSkill(string? name)
    {
        if (!CanAddSkill(name))
            return null;

        var id = name!.Trim();
        var knownId = KnownSkills.FirstOrDefault(skill => string.Equals(skill, id, StringComparison.OrdinalIgnoreCase));
        var row = new SkillMultiplierRow(knownId ?? id, null, null, isNew: true);
        _skills.Insert(0, row);
        return row;
    }

    public void DiscardSkill(SkillMultiplierRow row)
    {
        if (row.IsNew)
            _skills.Remove(row);
        else
            row.Discard();
    }

    public void Discard()
    {
        _skills.RemoveAll(row => row.IsNew);
        foreach (var field in Fields)
            field.Discard();
    }

    public SkillDistributionConfig ToConfig()
    {
        if (Fields.Any(field => !field.Valid))
            throw new InvalidDataException("Correct the highlighted values before applying changes.");

        var result = new SkillDistributionConfig
        {
            DistributionMode = DistributionMode.Value,
            SkillsCount = SkillsCount.Value,
            SameCategory = SameCategory.Value,
            AllowGym = AllowGym.Value,
            UseBonuses = UseBonuses.Value,
            UseEffectiveness = UseEffectiveness.Value,
            CauseFatigue = CauseFatigue.Value,
            XpMultiplier = XpMultiplier.Value,
            GymMultiplier = GymMultiplier.Value,
            EnableMultipliers = EnableMultipliers.Value
        };
        foreach (var row in Skills)
            row.WriteTo(result);

        return result;
    }
}
