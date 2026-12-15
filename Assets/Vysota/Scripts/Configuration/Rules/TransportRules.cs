using System.IO;

namespace Vysota
{
    public sealed class TransportRules
    {
        public const int BusCapacity=8;
        public float BusArrival { get; }
        public float HornRange { get; }
        public float HornRecovery { get; }
        public float HornInterval { get; }
        public float BusPickup { get; }
        public float BusDeparture { get; }
        public int ReturnDepartureSpeed { get; }
        public int ReturnAltitude { get; }
        public int ReturnClimb { get; }
        public int ReturnCruise { get; }
        public int ReturnApproachMin { get; }
        public int ReturnApproachMax { get; }
        public float ReturnDescentFactor { get; }
        public int ReturnTurnRate { get; }
        readonly TrickReward[] tricks;
        public TrickReward Trick(int id) => tricks[id];
        public int CarParkedSteer { get; }
        public int CarFastSteer { get; }
        public int SteeringSpeed { get; }
        public int SteeringRate { get; }
        public float CarStepDistance { get; }
        public float SparkTurn { get; }
        public float WhaleTurn { get; }
        public float JumpPowerSpeed { get; }
        public float DoubleSpinSpeed { get; }
        public float PowerJumpHeight { get; }
        public float FlipLift { get; }
        public float PowerJumpTime { get; }
        public float SpinJumpTime { get; }
        public float MinimumTrickSpeed { get; }
        public int TractorBrakeReverse { get; }
        public float TractorBrakeSpeed { get; }
        public int TractorBrakeAcceleration { get; }
        public int TractorDirectionChange { get; }
        public float TractorCoast { get; }
        public float TractorAcceleration { get; }
        public float TractorBrakeSteering { get; }
        public float TractorSteering { get; }
        public float TractorSteerSpeed { get; }
        public float TractorBrakeTurn { get; }
        public int TractorLowTurn { get; }
        public int TractorHighTurn { get; }
        public int TractorTurnSpeed { get; }
        public float TractorBrakeSkid { get; }
        public float TractorSkid { get; }
        public int TractorSkidSpeed { get; }
        public int TractorBrakeSlipRate { get; }
        public int TractorSlipRate { get; }
        public float TractorImpactSpeed { get; }
        public float CollisionRestitution { get; }
        public float SwitchInterval { get; }
        public float DriftInterval { get; }
        public float DriftDecay { get; }
        public float TractorJumpCooldown { get; }
        public int SparkBoostSpeed { get; }
        public int SparkCruiseSpeed { get; }
        public int WhaleBoostSpeed { get; }
        public int WhaleCruiseSpeed { get; }
        public int FishingCruiseSpeed { get; }
        public int AircraftBoostSpeed { get; }
        public int AircraftCruiseSpeed { get; }
        public float VerticalThrottle { get; }
        public int WhaleAcceleration { get; }
        public int SparkAcceleration { get; }
        public int AircraftAcceleration { get; }
        public int BrakeDeceleration { get; }
        public int ReverseAcceleration { get; }
        public float CoastDeceleration { get; }
        public float Acceleration { get; }
        public float Wheelbase { get; }
        public int CarPrice { get; }
        public float BoardReach { get; }
        public float TractorReach { get; }
        public float ComboWindow { get; }
        public float ReturnTime { get; }
        public float Span { get; }
        public float TractorReverse { get; }
        public float TractorBoostSpeed { get; }
        public float TractorSpeed { get; }
        public float TractorBoostAcceleration { get; }
        public int TractorSlideAngle { get; }
        public float TractorSlideSpeed { get; }
        public int TractorIntegrationHz { get; }
        public float TractorJumpHeight { get; }
        public float TractorJumpSeconds { get; }
        public int CarBoostSpeed { get; }
        public float CarSpeed { get; }
        public float CarReverse { get; }

        internal TransportRules(TransportConfig source, BinaryWriter canonical)
        {
            BusArrival = GameRules.Positive(source.BusArrival, nameof(TransportConfig.BusArrival), canonical);
            HornRange = GameRules.Positive(source.HornRange, nameof(TransportConfig.HornRange), canonical);
            HornRecovery = GameRules.Positive(source.HornRecovery, nameof(TransportConfig.HornRecovery), canonical);
            HornInterval = GameRules.Positive(source.HornInterval, nameof(TransportConfig.HornInterval), canonical);
            BusPickup = GameRules.Positive(source.BusPickup, nameof(TransportConfig.BusPickup), canonical);
            BusDeparture = GameRules.Positive(source.BusDeparture, nameof(TransportConfig.BusDeparture), canonical);
            ReturnDepartureSpeed = GameRules.Positive(source.ReturnDepartureSpeed, nameof(TransportConfig.ReturnDepartureSpeed), canonical);
            ReturnAltitude = GameRules.Positive(source.ReturnAltitude, nameof(TransportConfig.ReturnAltitude), canonical);
            ReturnClimb = GameRules.Positive(source.ReturnClimb, nameof(TransportConfig.ReturnClimb), canonical);
            ReturnCruise = GameRules.Positive(source.ReturnCruise, nameof(TransportConfig.ReturnCruise), canonical);
            ReturnApproachMin = GameRules.Positive(source.ReturnApproachMin, nameof(TransportConfig.ReturnApproachMin), canonical);
            ReturnApproachMax = GameRules.Positive(source.ReturnApproachMax, nameof(TransportConfig.ReturnApproachMax), canonical);
            ReturnDescentFactor = GameRules.Positive(source.ReturnDescentFactor, nameof(TransportConfig.ReturnDescentFactor), canonical);
            ReturnTurnRate = GameRules.Positive(source.ReturnTurnRate, nameof(TransportConfig.ReturnTurnRate), canonical);
            if (source.Tricks == null || source.Tricks.Length != 8) throw new InvalidDataException("Transport.Tricks");
            tricks = (TrickReward[])source.Tricks.Clone();
            for (int i = 0; i < tricks.Length; i++)
            {
                var row = tricks[i];
                if (row.Id != i || row.Points < 0 || row.Progress < 0) throw new InvalidDataException("Transport trick ID or reward");
                canonical.Write(row.Id); canonical.Write(row.Points); canonical.Write(row.Progress);
            }

            CarParkedSteer = GameRules.Positive(source.CarParkedSteer, nameof(TransportConfig.CarParkedSteer), canonical);
            CarFastSteer = GameRules.Positive(source.CarFastSteer, nameof(TransportConfig.CarFastSteer), canonical);
            SteeringSpeed = GameRules.Positive(source.SteeringSpeed, nameof(TransportConfig.SteeringSpeed), canonical);
            SteeringRate = GameRules.Positive(source.SteeringRate, nameof(TransportConfig.SteeringRate), canonical);
            CarStepDistance = GameRules.Positive(source.CarStepDistance, nameof(TransportConfig.CarStepDistance), canonical);
            SparkTurn = GameRules.Positive(source.SparkTurn, nameof(TransportConfig.SparkTurn), canonical);
            WhaleTurn = GameRules.Positive(source.WhaleTurn, nameof(TransportConfig.WhaleTurn), canonical);
            JumpPowerSpeed = GameRules.Positive(source.JumpPowerSpeed, nameof(TransportConfig.JumpPowerSpeed), canonical);
            DoubleSpinSpeed = GameRules.Positive(source.DoubleSpinSpeed, nameof(TransportConfig.DoubleSpinSpeed), canonical);
            PowerJumpHeight = GameRules.Positive(source.PowerJumpHeight, nameof(TransportConfig.PowerJumpHeight), canonical);
            FlipLift = GameRules.Positive(source.FlipLift, nameof(TransportConfig.FlipLift), canonical);
            PowerJumpTime = GameRules.Positive(source.PowerJumpTime, nameof(TransportConfig.PowerJumpTime), canonical);
            SpinJumpTime = GameRules.Positive(source.SpinJumpTime, nameof(TransportConfig.SpinJumpTime), canonical);
            MinimumTrickSpeed = GameRules.Positive(source.MinimumTrickSpeed, nameof(TransportConfig.MinimumTrickSpeed), canonical);
            TractorBrakeReverse = GameRules.Positive(source.TractorBrakeReverse, nameof(TransportConfig.TractorBrakeReverse), canonical);
            TractorBrakeSpeed = GameRules.Positive(source.TractorBrakeSpeed, nameof(TransportConfig.TractorBrakeSpeed), canonical);
            TractorBrakeAcceleration = GameRules.Positive(source.TractorBrakeAcceleration, nameof(TransportConfig.TractorBrakeAcceleration), canonical);
            TractorDirectionChange = GameRules.Positive(source.TractorDirectionChange, nameof(TransportConfig.TractorDirectionChange), canonical);
            TractorCoast = GameRules.Positive(source.TractorCoast, nameof(TransportConfig.TractorCoast), canonical);
            TractorAcceleration = GameRules.Positive(source.TractorAcceleration, nameof(TransportConfig.TractorAcceleration), canonical);
            TractorBrakeSteering = GameRules.Positive(source.TractorBrakeSteering, nameof(TransportConfig.TractorBrakeSteering), canonical);
            TractorSteering = GameRules.Positive(source.TractorSteering, nameof(TransportConfig.TractorSteering), canonical);
            TractorSteerSpeed = GameRules.Positive(source.TractorSteerSpeed, nameof(TransportConfig.TractorSteerSpeed), canonical);
            TractorBrakeTurn = GameRules.Positive(source.TractorBrakeTurn, nameof(TransportConfig.TractorBrakeTurn), canonical);
            TractorLowTurn = GameRules.Positive(source.TractorLowTurn, nameof(TransportConfig.TractorLowTurn), canonical);
            TractorHighTurn = GameRules.Positive(source.TractorHighTurn, nameof(TransportConfig.TractorHighTurn), canonical);
            TractorTurnSpeed = GameRules.Positive(source.TractorTurnSpeed, nameof(TransportConfig.TractorTurnSpeed), canonical);
            TractorBrakeSkid = GameRules.Positive(source.TractorBrakeSkid, nameof(TransportConfig.TractorBrakeSkid), canonical);
            TractorSkid = GameRules.Positive(source.TractorSkid, nameof(TransportConfig.TractorSkid), canonical);
            TractorSkidSpeed = GameRules.Positive(source.TractorSkidSpeed, nameof(TransportConfig.TractorSkidSpeed), canonical);
            TractorBrakeSlipRate = GameRules.Positive(source.TractorBrakeSlipRate, nameof(TransportConfig.TractorBrakeSlipRate), canonical);
            TractorSlipRate = GameRules.Positive(source.TractorSlipRate, nameof(TransportConfig.TractorSlipRate), canonical);
            TractorImpactSpeed = GameRules.Positive(source.TractorImpactSpeed, nameof(TransportConfig.TractorImpactSpeed), canonical);
            CollisionRestitution = GameRules.Positive(source.CollisionRestitution, nameof(TransportConfig.CollisionRestitution), canonical);
            SwitchInterval = GameRules.Positive(source.SwitchInterval, nameof(TransportConfig.SwitchInterval), canonical);
            DriftInterval = GameRules.Positive(source.DriftInterval, nameof(TransportConfig.DriftInterval), canonical);
            DriftDecay = GameRules.Positive(source.DriftDecay, nameof(TransportConfig.DriftDecay), canonical);
            TractorJumpCooldown = GameRules.Positive(source.TractorJumpCooldown, nameof(TransportConfig.TractorJumpCooldown), canonical);
            SparkBoostSpeed = GameRules.Positive(source.SparkBoostSpeed, nameof(TransportConfig.SparkBoostSpeed), canonical);
            SparkCruiseSpeed = GameRules.Positive(source.SparkCruiseSpeed, nameof(TransportConfig.SparkCruiseSpeed), canonical);
            WhaleBoostSpeed = GameRules.Positive(source.WhaleBoostSpeed, nameof(TransportConfig.WhaleBoostSpeed), canonical);
            WhaleCruiseSpeed = GameRules.Positive(source.WhaleCruiseSpeed, nameof(TransportConfig.WhaleCruiseSpeed), canonical);
            FishingCruiseSpeed = GameRules.Positive(source.FishingCruiseSpeed, nameof(TransportConfig.FishingCruiseSpeed), canonical);
            AircraftBoostSpeed = GameRules.Positive(source.AircraftBoostSpeed, nameof(TransportConfig.AircraftBoostSpeed), canonical);
            AircraftCruiseSpeed = GameRules.Positive(source.AircraftCruiseSpeed, nameof(TransportConfig.AircraftCruiseSpeed), canonical);
            VerticalThrottle = GameRules.Positive(source.VerticalThrottle, nameof(TransportConfig.VerticalThrottle), canonical);
            WhaleAcceleration = GameRules.Positive(source.WhaleAcceleration, nameof(TransportConfig.WhaleAcceleration), canonical);
            SparkAcceleration = GameRules.Positive(source.SparkAcceleration, nameof(TransportConfig.SparkAcceleration), canonical);
            AircraftAcceleration = GameRules.Positive(source.AircraftAcceleration, nameof(TransportConfig.AircraftAcceleration), canonical);
            BrakeDeceleration = GameRules.Positive(source.BrakeDeceleration, nameof(TransportConfig.BrakeDeceleration), canonical);
            ReverseAcceleration = GameRules.Positive(source.ReverseAcceleration, nameof(TransportConfig.ReverseAcceleration), canonical);
            CoastDeceleration = GameRules.Positive(source.CoastDeceleration, nameof(TransportConfig.CoastDeceleration), canonical);
            Acceleration = GameRules.Positive(source.Acceleration, nameof(TransportConfig.Acceleration), canonical);
            Wheelbase = GameRules.Positive(source.Wheelbase, nameof(TransportConfig.Wheelbase), canonical);
            CarPrice = GameRules.Positive(source.CarPrice, nameof(TransportConfig.CarPrice), canonical);
            BoardReach = GameRules.Positive(source.BoardReach, nameof(TransportConfig.BoardReach), canonical);
            TractorReach = GameRules.Positive(source.TractorReach, nameof(TransportConfig.TractorReach), canonical);
            ComboWindow = GameRules.Positive(source.ComboWindow, nameof(TransportConfig.ComboWindow), canonical);
            ReturnTime = GameRules.Positive(source.ReturnTime, nameof(TransportConfig.ReturnTime), canonical);
            Span = GameRules.Positive(source.Span, nameof(TransportConfig.Span), canonical);
            TractorReverse = GameRules.Positive(source.TractorReverse, nameof(TransportConfig.TractorReverse), canonical);
            TractorBoostSpeed = GameRules.Positive(source.TractorBoostSpeed, nameof(TransportConfig.TractorBoostSpeed), canonical);
            TractorSpeed = GameRules.Positive(source.TractorSpeed, nameof(TransportConfig.TractorSpeed), canonical);
            TractorBoostAcceleration = GameRules.Positive(source.TractorBoostAcceleration, nameof(TransportConfig.TractorBoostAcceleration), canonical);
            TractorSlideAngle = GameRules.Positive(source.TractorSlideAngle, nameof(TransportConfig.TractorSlideAngle), canonical);
            TractorSlideSpeed = GameRules.Positive(source.TractorSlideSpeed, nameof(TransportConfig.TractorSlideSpeed), canonical);
            TractorIntegrationHz = GameRules.Positive(source.TractorIntegrationHz, nameof(TransportConfig.TractorIntegrationHz), canonical);
            TractorJumpHeight = GameRules.Positive(source.TractorJumpHeight, nameof(TransportConfig.TractorJumpHeight), canonical);
            TractorJumpSeconds = GameRules.Positive(source.TractorJumpSeconds, nameof(TransportConfig.TractorJumpSeconds), canonical);
            CarBoostSpeed = GameRules.Positive(source.CarBoostSpeed, nameof(TransportConfig.CarBoostSpeed), canonical);
            CarSpeed = GameRules.Positive(source.CarSpeed, nameof(TransportConfig.CarSpeed), canonical);
            CarReverse = GameRules.Positive(source.CarReverse, nameof(TransportConfig.CarReverse), canonical);
        }
    }
}
