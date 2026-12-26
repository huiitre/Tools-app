namespace Tools.Api.Modules.EliteDangerous.Outfitting.Domain;

// Fiche complète d'un vaisseau équipé. Vitesses, rotation et recharges : 4 points d'énergie dans le système concerné.
public sealed record ShipStatistics(
    double Price, MassStatistics Mass, JumpStatistics Jump, MotionStatistics Motion, PowerStatistics Power,
    ShieldStatistics Shield, HullStatistics Hull, WeaponStatistics Weapons);

// Tonnes. Unladen : sans carburant ni cargaison, comme UnladenMass du journal.
public sealed record MassStatistics(double Hull, double Unladen, double Laden, double Fuel, double ReserveFuel, int Cargo, int Passengers);

// Années-lumière. Max : un seul saut, avec juste le carburant qu'il consomme (MaxJumpRange du journal). Range : tout le réservoir.
// Drive null : aucun FSD.
public sealed record JumpStatistics(double Max, double FullTank, double Laden, double RangeUnladen, double RangeLaden, JumpDrive? Drive);

// FSD amélioré, tel qu'un calcul de route le demande. RangeBonus : survolteur Guardian, en années-lumière.
public sealed record JumpDrive(double OptimalMass, double MaxFuel, double FuelMultiplier, double FuelPower, int SuperchargeMultiplier, double RangeBonus);

// Boost null : répartiteur trop faible pour la propulsion auxiliaire. Vitesses en m/s, rotations en degrés/s.
public sealed record MotionStatistics(double Speed, double? Boost, double Pitch, double Roll, double Yaw);

public sealed record PowerStatistics(double Available, double Retracted, double Deployed);

// Une valeur par type de dégâts.
public sealed record ByDamageType(double Kinetic, double Thermal, double Explosive);

// Points de bouclier (MJ). Effective : dégâts à infliger pour le vider, par type. Recover : retour après effondrement ;
// Recharge : de la moitié au plein. Secondes, null sans générateur.
public sealed record ShieldStatistics(double Strength, ByDamageType Resistances, ByDamageType Effective, double Cells, double? Recover, double? Recharge);

// ModuleProtection : part des dégâts aux modules absorbée par les renforts ; ModuleArmour : ce qu'ils peuvent absorber.
public sealed record HullStatistics(
    double Armour, double Hardness, ByDamageType Resistances, double CausticResistance, ByDamageType Effective, double ModuleArmour, double ModuleProtection);

// Par seconde. Sustained : rechargements compris. CapacitorSeconds : tir continu avant de vider le condensateur, null s'il tient.
public sealed record WeaponStatistics(
    double Damage, double SustainedDamage, DamageShares SustainedByType, double Energy, double Heat, double? CapacitorSeconds, List<WeaponLine> Lines);

public sealed record WeaponLine(string Slot, double Damage, double SustainedDamage, double Piercing, double Range, double Falloff, double Energy, double Heat);
