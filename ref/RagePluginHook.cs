// REFERENCE-ONLY stub of RAGE Plugin Hook (assembly "RagePluginHook" 0.0.0.0), used only to COMPILE the packs.
// Never copy it to the game: RPH loads the real assembly at runtime. It declares only members already called by
// the working plugins installed here (ref/rage_catalog.txt), so the compiler refuses anything unverified, and
// tools/check_refs.js re-checks every emitted reference against that catalog after each build.
#pragma warning disable 660, 661, 649, 169, 67
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Rage
{
    public interface ISpatial { }
    public interface IHandleable { PoolHandle Handle { get; } bool IsValid(); }

    public struct PoolHandle
    {
        public uint Value { get { throw null; } }
        public static implicit operator uint(PoolHandle h) { throw null; }
    }

    public struct Vector3
    {
        public float X, Y, Z;
        public Vector3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static Vector3 Zero { get { throw null; } }
        public static Vector3 RelativeBack { get { throw null; } }
        public static Vector3 RelativeLeft { get { throw null; } }
        public static Vector3 RelativeRight { get { throw null; } }
        public Vector3 Around(float distance) { throw null; }
        public Vector3 Around(float min, float max) { throw null; }
        public Vector3 Around2D(float distance) { throw null; }
        public Vector3 Around2D(float min, float max) { throw null; }
        public float DistanceTo(ISpatial s) { throw null; }
        public float DistanceTo(Vector3 v) { throw null; }
        public float DistanceTo2D(Vector3 v) { throw null; }
        public static Vector3 Normalize(Vector3 v) { throw null; }
        public static float Distance(Vector3 a, Vector3 b) { throw null; }
        public static Vector3 operator +(Vector3 a, Vector3 b) { throw null; }
        public static Vector3 operator -(Vector3 a, Vector3 b) { throw null; }
        public static Vector3 operator *(Vector3 a, float f) { throw null; }
        public static bool operator ==(Vector3 a, Vector3 b) { throw null; }
        public static bool operator !=(Vector3 a, Vector3 b) { throw null; }
    }

    public struct Rotator
    {
        public float Pitch, Roll, Yaw;
        public Rotator(float pitch, float roll, float yaw) { Pitch = pitch; Roll = roll; Yaw = yaw; }
        public static Rotator Zero { get { throw null; } }
    }

    public struct Quaternion { public Quaternion(float x, float y, float z, float w) { } }

    public struct Model
    {
        public Model(string name) { }
        public Model(uint hash) { }
        public static implicit operator Model(string name) { throw null; }
        public bool IsInCdImage { get { throw null; } }
        public bool IsLoaded { get { throw null; } }
        public bool IsValid { get { throw null; } }
        public string Name { get { throw null; } }
        public void Load() { }
        public void GetDimensions(out Vector3 min, out Vector3 max) { throw null; }
    }

    public struct AnimationDictionary
    {
        public AnimationDictionary(string name) { }
        public static implicit operator AnimationDictionary(string name) { throw null; }
    }

    public struct WeaponAsset
    {
        public WeaponAsset(string name) { }
        public static implicit operator WeaponAsset(string name) { throw null; }
    }

    public struct RelationshipGroup
    {
        public RelationshipGroup(string name) { }
        public static implicit operator RelationshipGroup(string name) { throw null; }
        public static RelationshipGroup Cop { get { throw null; } }
        public string Name { get { throw null; } }
        public void SetRelationshipWith(RelationshipGroup other, Relationship r) { }
        public static bool operator ==(RelationshipGroup a, RelationshipGroup b) { throw null; }
        public static bool operator !=(RelationshipGroup a, RelationshipGroup b) { throw null; }
    }

    public struct DecisionMaker { public DecisionMaker(uint hash) { } }
    public struct VehicleDoorPropertyWrapper { public VehicleDoor this[int i] { get { throw null; } } }
    public struct VehicleWindowPropertyWrapper { public VehicleWindow this[int i] { get { throw null; } } }

    // Enum values are game values passed by cast; only the type names matter at runtime.
    public enum AnimationFlags { }
    public enum BlipSprite { }
    public enum EnterVehicleFlags { }
    public enum LeaveVehicleFlags { }
    public enum GetEntitiesFlags { }
    public enum LicensePlateStyle { }
    public enum PedBoneId { }
    public enum Relationship { }
    public enum TaskStatus { }
    public enum VehicleConvertibleRoofState { }
    public enum VehicleDrivingFlags { }
    public enum VehicleLockStatus { }
    public enum VehicleManeuver { }
    public enum WeaponHash { }

    public sealed class Blip
    {
        public Blip(Entity e) { }
        public Blip(Vector3 position) { }
        public Blip(Vector3 position, float radius) { }
        public BlipSprite Sprite { get { throw null; } set { } }
        public Entity Entity { get { throw null; } }
        public Vector3 Position { get { throw null; } set { } }
        public float Alpha { get { throw null; } set { } }
        public string Name { get { throw null; } set { } }
        public int Angle { set { } }
        public Color Color { set { } }
        public bool IsRouteEnabled { set { } }
        public int Order { set { } }
        public Color RouteColor { set { } }
        public float Scale { set { } }
        public float DistanceTo(ISpatial s) { throw null; }
        public void Delete() { }
        public void DisableRoute() { }
        public void EnableRoute(Color c) { }
        public void Flash(int interval, int duration) { }
        public static implicit operator bool(Blip b) { throw null; }
        public static bool operator ==(Blip a, Blip b) { throw null; }
        public static bool operator !=(Blip a, Blip b) { throw null; }
    }

    public abstract class Entity : ISpatial, IHandleable
    {
        PoolHandle IHandleable.Handle { get { throw null; } }
        public bool IsValid() { throw null; }
        public Blip AttachBlip() { throw null; }
        public Blip GetAttachedBlip() { throw null; }
        public Model Model { get { throw null; } }
        public Vector3 GetOffsetPosition(Vector3 offset) { throw null; }
        public Vector3 GetOffsetPositionFront(float d) { throw null; }
        public Vector3 AbovePosition { get { throw null; } }
        public Vector3 ForwardVector { get { throw null; } }
        public Vector3 FrontPosition { get { throw null; } }
        public Vector3 LeftPosition { get { throw null; } }
        public Vector3 RearPosition { get { throw null; } }
        public Vector3 RightPosition { get { throw null; } }
        public Vector3 Position { get { throw null; } set { } }
        public bool HasBone(string name) { throw null; }
        public int GetBoneIndex(string name) { throw null; }
        public bool IsAlive { get { throw null; } }
        public bool IsDead { get { throw null; } }
        public bool IsOnFire { get { throw null; } set { } }
        public int Health { get { throw null; } set { } }
        public int MaxHealth { get { throw null; } set { } }
        public float DistanceTo(ISpatial s) { throw null; }
        public float DistanceTo(Vector3 v) { throw null; }
        public float DistanceTo2D(ISpatial s) { throw null; }
        public float DistanceTo2D(Vector3 v) { throw null; }
        public float Heading { get { throw null; } set { } }
        public float Speed { get { throw null; } }
        public void AttachTo(Entity target, int bone, Vector3 offset, Rotator rotation) { }
        public void Delete() { }
        public void Detach() { }
        public void Dismiss() { }
        public void Face(ISpatial s) { }
        public void Face(Vector3 v) { }
        public void SetPositionWithSnap(Vector3 v) { }
        public void SetRotationRoll(float roll) { }
        public Rotator AngularVelocity { set { } }
        public bool CanBeDamaged { set { } }
        public Entity CollisionIgnoredEntity { set { } }
        public bool IsBulletProof { set { } }
        public bool IsCollisionEnabled { set { } }
        public bool IsCollisionProof { set { } }
        public bool IsExplosionProof { set { } }
        public bool IsGravityDisabled { set { } }
        public bool IsInvincible { set { } }
        public bool IsMeleeProof { set { } }
        public bool IsPersistent { set { } }
        public bool IsPositionFrozen { set { } }
        public bool IsVisible { set { } }
        public Quaternion Orientation { set { } }
        public Rotator Rotation { set { } }
        public Vector3 Velocity { set { } }
        public static implicit operator bool(Entity e) { throw null; }
        public static bool operator ==(Entity a, Entity b) { throw null; }
        public static bool operator !=(Entity a, Entity b) { throw null; }
    }

    public sealed class Ped : Entity
    {
        public Ped() { }
        public Ped(Model model, Vector3 position, float heading) { }
        public Ped(Vector3 position) { }
        public Ped(Vector3 position, float heading) { }
        public Ped Clone() { throw null; }
        public PedInventory Inventory { get { throw null; } }
        public Ped[] GetNearbyPeds(int max) { throw null; }
        public RelationshipGroup RelationshipGroup { get { throw null; } set { } }
        public TaskInvoker Tasks { get { throw null; } }
        public Vector3 GetBonePosition(PedBoneId bone) { throw null; }
        public Vehicle CurrentVehicle { get { throw null; } }
        public Vehicle LastVehicle { get { throw null; } }
        public bool IsInAnyVehicle(bool atGetIn) { throw null; }
        public bool IsInVehicle(Vehicle v, bool atGetIn) { throw null; }
        public bool IsAnySpeechPlaying { get { throw null; } }
        public bool IsCuffed { get { throw null; } }
        public bool IsFemale { get { throw null; } }
        public bool IsHuman { get { throw null; } }
        public bool IsInAnyPoliceVehicle { get { throw null; } }
        public bool IsMale { get { throw null; } }
        public bool IsPlayer { get { throw null; } }
        public int GetBoneIndex(PedBoneId bone) { throw null; }
        public int Armor { get { throw null; } set { } }
        public void Kill() { }
        public void PlayAmbientSpeech(string speech) { }
        public void ResetVariation() { }
        public void SetVariation(int component, int drawable, int texture) { }
        public void WarpIntoVehicle(Vehicle v, int seat) { }
        public int Accuracy { set { } }
        public bool BlockPermanentEvents { set { } }
        public bool CanRagdoll { set { } }
        public DecisionMaker DecisionMaker { set { } }
        public bool KeepTasks { set { } }
        public int Money { set { } }
    }

    public sealed class Vehicle : Entity
    {
        public Vehicle(Model model, Vector3 position) { }
        public Vehicle(Model model, Vector3 position, float heading) { }
        public Ped CreateRandomDriver() { throw null; }
        public Ped Driver { get { throw null; } }
        public Ped[] Occupants { get { throw null; } }
        public Ped[] Passengers { get { throw null; } }
        public VehicleDoorPropertyWrapper Doors { get { throw null; } }
        public VehicleDoor[] GetDoors() { throw null; }
        public VehicleWindowPropertyWrapper Windows { get { throw null; } }
        public Color PrimaryColor { get { throw null; } set { } }
        public int? GetFreePassengerSeatIndex() { throw null; }
        public int? GetFreeSeatIndex() { throw null; }
        public bool IsSeatFree(int seat) { throw null; }
        public bool HasOccupants { get { throw null; } }
        public bool HasTowArm { get { throw null; } }
        public bool IsDriveable { get { throw null; } }
        public bool IsOnAllWheels { get { throw null; } }
        public bool IsPoliceVehicle { get { throw null; } }
        public bool IsSirenOn { get { throw null; } set { } }
        public bool IsSirenSilent { get { throw null; } set { } }
        public float EngineHealth { get { throw null; } set { } }
        public float TopSpeed { get { throw null; } set { } }
        public void Deform(Vector3 offset, float radius, float amount) { }
        public void Explode() { }
        public void Explode(bool instant) { }
        public void Repair() { }
        public void TowVehicle(Vehicle v, bool rear) { }
        public TimeSpan AlarmTimeLeft { set { } }
        public bool CanTiresBurst { set { } }
        public VehicleConvertibleRoofState ConvertibleRoofState { set { } }
        public float DesiredVerticalFlightPhase { set { } }
        public float DirtLevel { set { } }
        public float DriveForce { set { } }
        public float FuelLevel { set { } }
        public float FuelTankHealth { set { } }
        public bool IsDeformationEnabled { set { } }
        public bool IsEngineOn { set { } }
        public bool IsStolen { set { } }
        public string LicensePlate { set { } }
        public LicensePlateStyle LicensePlateStyle { set { } }
        public VehicleLockStatus LockStatus { set { } }
        public byte NumberOfGears { set { } }
        public Color PearlescentColor { set { } }
        public Color RimColor { set { } }
        public Color SecondaryColor { set { } }
        public float SteeringAngle { set { } }
        public float SteeringScale { set { } }
        public float VerticalFlightPhase { set { } }
    }

    public sealed class Object : Entity
    {
        public Object(Model model, Vector3 position) { }
        public Object(Model model, Vector3 position, float heading) { }
    }

    public sealed class VehicleDoor { public void Close(bool instant) { } public void Open(bool instant) { } }
    public sealed class VehicleWindow { public void RollDown() { } public void Smash() { } }
    public sealed class Player { public Ped Character { get { throw null; } } }
    public sealed class WeaponDescriptor { }
    public sealed class GameConsole { public void Print(string text) { } }

    public sealed class PedInventory
    {
        public bool HasLoadedWeapon { get { throw null; } }
        public WeaponDescriptor GiveNewWeapon(WeaponAsset weapon, short ammo, bool equip) { throw null; }
        public void AddComponentToWeapon(WeaponAsset weapon, string component) { }
    }

    public class Task
    {
        public static Task GetTask(Ped ped, string name) { throw null; }
        public void WaitForCompletion() { }
        public void WaitForCompletion(int timeout) { }
        public void WaitForStatus(TaskStatus status) { }
    }

    public sealed class AnimationTask : Task { }

    public sealed class TaskInvoker
    {
        public AnimationTask PlayAnimation(AnimationDictionary dict, string name, float blendIn, AnimationFlags flags) { throw null; }
        public Task AimWeaponAt(Entity target, int ms) { throw null; }
        public Task ChaseWithGroundVehicle(Ped target) { throw null; }
        public Task Cower(int ms) { throw null; }
        public Task CruiseWithVehicle(Vehicle v, float speed, VehicleDrivingFlags flags) { throw null; }
        public Task CruiseWithVehicle(float speed) { throw null; }
        public Task CruiseWithVehicle(float speed, VehicleDrivingFlags flags) { throw null; }
        public Task DriveToPosition(Vector3 pos, float speed, VehicleDrivingFlags flags) { throw null; }
        public Task DriveToPosition(Vector3 pos, float speed, VehicleDrivingFlags flags, float acceptedDistance) { throw null; }
        public Task DriveToPosition(Vehicle v, Vector3 pos, float speed, VehicleDrivingFlags flags, float acceptedDistance) { throw null; }
        public Task EnterVehicle(Vehicle v, int seat) { throw null; }
        public Task EnterVehicle(Vehicle v, int seat, int timeout) { throw null; }
        public Task FightAgainst(Ped target) { throw null; }
        public Task FightAgainst(Ped target, int ms) { throw null; }
        public Task FightAgainstClosestHatedTarget(float radius) { throw null; }
        public Task FightAgainstClosestHatedTarget(float radius, int ms) { throw null; }
        public Task Flee(Ped from, float distance, int ms) { throw null; }
        public Task Flee(Vector3 from, float distance, int ms) { throw null; }
        public Task FollowNavigationMeshToPosition(Vector3 pos, float heading, float speed) { throw null; }
        public Task FollowNavigationMeshToPosition(Vector3 pos, float heading, float speed, float distanceToSlide) { throw null; }
        public Task LandPlane(Vector3 runwayStart, Vector3 runwayEnd) { throw null; }
        public Task LeaveVehicle(LeaveVehicleFlags flags) { throw null; }
        public Task LeaveVehicle(Vehicle v, LeaveVehicleFlags flags) { throw null; }
        public Task PerformDrivingManeuver(Vehicle v, VehicleManeuver m, int ms) { throw null; }
        public Task PutHandsUp(int ms, Ped facing) { throw null; }
        public Task ReactAndFlee(Ped from) { throw null; }
        public Task StandStill(int ms) { throw null; }
        public Task Wander() { throw null; }
        public TaskStatus CurrentTaskStatus { get { throw null; } }
        public void Clear() { }
        public void ClearImmediately() { }
        public void ClearSecondary() { }
    }

    public static class Game
    {
        public static GameConsole Console { get { throw null; } }
        public static Player LocalPlayer { get { throw null; } }
        public static bool IsKeyDown(Keys key) { throw null; }
        public static bool IsKeyDownRightNow(Keys key) { throw null; }
        public static string GetLocalizedString(string key) { throw null; }
        public static uint DisplayNotification(string text) { throw null; }
        public static uint DisplayNotification(string txd, string txn, string title, string subtitle, string text) { throw null; }
        public static uint GameTime { get { throw null; } }
        public static void DisplayHelp(string text) { }
        public static void DisplayHelp(string text, int ms) { }
        public static void DisplaySubtitle(string text) { }
        public static void DisplaySubtitle(string text, int ms) { }
        public static void FadeScreenIn(int ms) { }
        public static void FadeScreenIn(int ms, bool wait) { }
        public static void FadeScreenOut(int ms) { }
        public static void FadeScreenOut(int ms, bool wait) { }
        public static void LogTrivial(string text) { }
        public static void SetRelationshipBetweenRelationshipGroups(RelationshipGroup a, RelationshipGroup b, Relationship r) { }
    }

    public sealed class GameFiber
    {
        public static GameFiber StartNew(ThreadStart start) { throw null; }
        public static GameFiber StartNew(ThreadStart start, string name) { throw null; }
        public static void Sleep(int ms) { }
        public static void Wait(int ms) { }
        public static void WaitUntil(Func<bool> condition) { }
        public static void WaitUntil(Func<bool> condition, int timeout) { }
        public static void WaitWhile(Func<bool> condition) { }
        public static void WaitWhile(Func<bool> condition, int timeout) { }
        public static void Yield() { }
        public bool IsAlive { get { throw null; } }
        public void Abort() { }
    }

    public sealed class InitializationFile
    {
        public InitializationFile(string path) { }
        public void Create() { }
        public bool Exists() { throw null; }
        public bool DoesKeyExist(string section, string key) { throw null; }
        public bool DoesSectionExist(string section) { throw null; }
        public bool ReadBoolean(string section, string key, bool def) { throw null; }
        public int ReadInt32(string section, string key, int def) { throw null; }
        public float ReadSingle(string section, string key, float def) { throw null; }
        public string ReadString(string section, string key, string def) { throw null; }
        public void Write(string section, string key, string value) { }
        public void Write(string section, string key, bool value) { }
    }

    public static class MathHelper
    {
        public static Vector3 ConvertHeadingToDirection(float heading) { throw null; }
        public static float ConvertDegreesToRadians(float degrees) { throw null; }
        public static float ConvertMetersPerSecondToMilesPerHour(float ms) { throw null; }
        public static float ConvertMilesPerHourToMetersPerSecond(float mph) { throw null; }
        public static float GetRandomSingle(float min, float max) { throw null; }
    }

    public static class World
    {
        public static Blip[] GetAllBlips() { throw null; }
        public static Entity[] GetEntities(Vector3 pos, float radius, GetEntitiesFlags flags) { throw null; }
        public static Ped[] GetAllPeds() { throw null; }
        public static Vector3 GetNextPositionOnStreet(Vector3 pos) { throw null; }
        public static Vehicle[] GetAllVehicles() { throw null; }
        public static float? GetGroundZ(Vector3 pos, bool ignoreWater, bool ignoreObjects) { throw null; }
        public static string GetStreetName(Vector3 pos) { throw null; }
    }
}

namespace Rage.Native
{
    public sealed class NativeArgument
    {
        public static implicit operator NativeArgument(bool v) { throw null; }
        public static implicit operator NativeArgument(int v) { throw null; }
        public static implicit operator NativeArgument(float v) { throw null; }
        public static implicit operator NativeArgument(byte v) { throw null; }
    }

    public static class NativeFunction
    {
        public static T CallByName<T>(string name, params NativeArgument[] args) { throw null; }
        public static dynamic Natives { get { throw null; } }
    }
}
