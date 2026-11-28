using System.Globalization;
using System.Numerics;
using SkillDistribution.Features.Config;
using SPTarkov.Server.Core.Models.Enums;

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

public sealed class SkillMultiplierRow(string id, Dictionary<string, float> sources, Dictionary<string, float> destinations)
{
    public string Id { get; } = id;
    public NumberField<float> Source { get; } = new(sources.GetValueOrDefault(id, 1f), 1f, 0f);
    public NumberField<float> Destination { get; } = new(destinations.GetValueOrDefault(id, 1f), 1f, 0f);
    private readonly bool _hadSource = sources.ContainsKey(id);
    private readonly bool _hadDestination = destinations.ContainsKey(id);
    public bool Changed => Source.Changed || Destination.Changed;
    public bool IsDefault => Source.IsDefault && Destination.IsDefault;

    public void Discard()
    {
        Source.Discard();
        Destination.Discard();
    }

    public void LoadDefault()
    {
        Source.LoadDefault();
        Destination.LoadDefault();
    }

    internal void WriteTo(SkillDistributionConfig config)
    {
        if (_hadSource || Source.HasExplicitEdit)
            config.SkillSourceMultipliers.Add(Id, Source.Value);
        if (_hadDestination || Destination.HasExplicitEdit)
            config.SkillDestinationMultipliers.Add(Id, Destination.Value);
    }
}

public sealed class ConfigEditor
{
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
    public IReadOnlyList<SkillMultiplierRow> Skills { get; }
    public IReadOnlyList<EditorField> Fields { get; }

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
        Skills = Enum.GetNames<SkillTypes>()
            .Where(id => !id.StartsWith("Bot", StringComparison.OrdinalIgnoreCase))
            .Concat(sources.Keys).Concat(destinations.Keys)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(id => new SkillMultiplierRow(id, sources, destinations))
            .ToArray();
        Fields = [
            DistributionMode, SkillsCount, SameCategory, AllowGym, UseBonuses, UseEffectiveness,
            CauseFatigue, XpMultiplier, GymMultiplier, EnableMultipliers,
            .. Skills.SelectMany(row => new EditorField[] { row.Source, row.Destination })
        ];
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
