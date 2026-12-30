using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using AxoPet.Models;
using AxoPet.Services;

namespace AxoPet.Simulation
{
    public readonly record struct RenderSignature(
        int Px,
        int Py,
        AxoSpriteFrame Frame,
        bool Flipped,
        int Rot,
        int Sx,
        int Sy,
        PetSize Size,
        AxoLifeStage Stage,
        AxoMorph Morph,
        int EquippedCount,
        int EquippedHash,
        bool HasAnimatedCosmetic,
        int EntityCount,
        string? BannerText,
        SpeechBubbleSize BannerSize
    );

    /// <summary>
    /// Full autonomous desktop pet simulation ported for Windows virtual screen coordinates (Y-down).
    /// Includes multi-screen hopping + Coucou, care/mood/personalities, egg/growth/Lagoon, 10 morphs,
    /// economy/cosmetics, focus reading &amp; break mug, contextual V6 PC reactions, edge-only, Zen, and Power Saver.
    /// </summary>
    public sealed class PetSimulation
    {
        private List<Rect> _screenBounds;
        public IReadOnlyList<Rect> ScreenBounds => _screenBounds;
        public int CurrentScreenIndex { get; private set; }
        public Rect Bounds { get; private set; }

        /// <summary>Primary display DPI scale factor (e.g. 1.0 at 96 DPI, 1.25 at 125%, 1.5 at 150%).</summary>
        public double DisplayScale { get; set; } = 1.0;

        // Multi-screen playful hopping (stays mostly on primary screen 0, visits secondary ~every 10 min)
        private double _nextScreenHopTimer = RandRange(570, 630);
        private double _secondaryScreenStayTimer;
        private double _secondaryScreenStayLimit = RandRange(13, 18);
        private bool _isCrossingScreens;
        private double _borderCrossAnimTimer;
        private const double BorderCrossAnimDuration = 1.65;

        // V3 Optional Care, Personality, Mood, Aging & Morph
        private bool _isCareSystemEnabled = PetPreferences.Shared.IsCareSystemEnabled;
        public bool IsCareSystemEnabled
        {
            get => _isCareSystemEnabled;
            set
            {
                _isCareSystemEnabled = value;
                PetPreferences.Shared.IsCareSystemEnabled = value;
                OnStatsChanged?.Invoke();
            }
        }

        private bool _isAgingEnabled = PetPreferences.Shared.IsAgingEnabled;
        public bool IsAgingEnabled
        {
            get => _isAgingEnabled;
            set
            {
                _isAgingEnabled = value;
                PetPreferences.Shared.IsAgingEnabled = value;
                OnStatsChanged?.Invoke();
            }
        }

        private AxoPersonality _personality = PetPreferences.Shared.Personality;
        public AxoPersonality Personality
        {
            get => _personality;
            set { _personality = value; PetPreferences.Shared.Personality = value; }
        }

        private string _petName = PetPreferences.Shared.PetName;
        public string PetName
        {
            get => _petName;
            set { _petName = value; PetPreferences.Shared.PetName = value; }
        }

        private AxoMorph _morph = PetPreferences.Shared.Morph;
        public AxoMorph Morph
        {
            get => _morph;
            set { _morph = value; PetPreferences.Shared.Morph = value; }
        }

        private AxoLifeStage _lifeStage = PetPreferences.Shared.LifeStage;
        public AxoLifeStage LifeStage
        {
            get => _lifeStage;
            set { _lifeStage = value; PetPreferences.Shared.LifeStage = value; }
        }

        public double StageAgeSeconds { get; set; } = PetPreferences.Shared.StageAgeSeconds;

        private double _stageThresholdSeconds = PetPreferences.Shared.StageThresholdSeconds;
        public double StageThresholdSeconds
        {
            get => _stageThresholdSeconds;
            set { _stageThresholdSeconds = value; PetPreferences.Shared.StageThresholdSeconds = value; }
        }

        private int _generation = PetPreferences.Shared.Generation;
        public int Generation
        {
            get => _generation;
            set { _generation = value; PetPreferences.Shared.Generation = value; }
        }

        public double Hunger { get; set; } = PetPreferences.Shared.Hunger;
        public double Happiness { get; set; } = PetPreferences.Shared.Happiness;

        // V5 Economy & Cosmetics
        private int _shells = PetPreferences.Shared.Shells;
        public int Shells
        {
            get => _shells;
            set { _shells = Math.Max(0, value); PetPreferences.Shared.Shells = _shells; }
        }

        public HashSet<AxoCosmetic> OwnedCosmetics { get; private set; } = PetPreferences.Shared.OwnedCosmetics;
        public Dictionary<CosmeticSlot, AxoCosmetic> EquippedCosmetics { get; private set; } = PetPreferences.Shared.EquippedCosmetics;
        private double _passiveShellTimer;

        public bool HasLegendaryCosmeticEquipped => EquippedCosmetics.Values.Any(c => c.Rarity() == MorphRarity.Legendary);

        private double _eggHatchingTimer;
        private double _lagoonAscendTimer;
        private double _moodHintCooldown = 45.0;
        private AxoMood _lastAlertedMood = AxoMood.Happy;
        private double _personalityQuirkTimer = RandRange(22, 42);
        private double _auraSparkleTimer = 0.6;
        private double _carePersistAccumulator;
        private bool _isDraggingEgg;

        public AxoMood CurrentMood
        {
            get
            {
                if (!IsCareSystemEnabled) return AxoMood.Happy;
                if (Hunger < 35) return AxoMood.Hungry;
                if (Happiness < 35) return AxoMood.Sulky;
                if (Happiness >= 80 && Hunger >= 55) return AxoMood.Ecstatic;
                return AxoMood.Happy;
            }
        }

        public bool IsElderCrownVisible =>
            IsAgingEnabled &&
            LifeStage == AxoLifeStage.Elder &&
            State != PetState.Egg &&
            State != PetState.Sleeping &&
            State != PetState.FocusReading &&
            !EquippedCosmetics.ContainsKey(CosmeticSlot.Hat);

        private double _previewDraggedTimer;

        // Pet physics & smooth animation transform
        public Point Position { get; set; }
        public Vector Velocity { get; set; } = new(0, 0);
        public bool FacingRight { get; set; }
        public double VisualScaleX { get; private set; } = 1.0;
        public double VisualScaleY { get; private set; } = 1.0;
        public double RotationAngle { get; private set; }
        public PetState State { get; set; } = PetState.Swimming;

        // 3-frame Krita turn-around animation
        private double _turnTimer;
        private const double TurnDuration = 0.24;
        private bool _turningToRight;

        // 2-frame Krita idle <-> swim transition animation
        private double _swimTransitionTimer;
        private const double SwimTransitionDuration = 0.22;
        private bool _transitioningToSwim = true;
        private PetState _lastMotionState = PetState.Swimming;

        // User preferences
        private PetSize _petSize = PetPreferences.Shared.PetSize;
        public PetSize PetSize
        {
            get => _petSize;
            set { _petSize = value; PetPreferences.Shared.PetSize = value; }
        }

        private bool _isFollowCursor = PetPreferences.Shared.IsFollowCursor;
        public bool IsFollowCursor
        {
            get => _isFollowCursor;
            set { _isFollowCursor = value; PetPreferences.Shared.IsFollowCursor = value; }
        }

        private bool _areSpeechBubblesEnabled = PetPreferences.Shared.AreSpeechBubblesEnabled;
        public bool AreSpeechBubblesEnabled
        {
            get => _areSpeechBubblesEnabled;
            set
            {
                _areSpeechBubblesEnabled = value;
                PetPreferences.Shared.AreSpeechBubblesEnabled = value;
                OnStatsChanged?.Invoke();
            }
        }

        private SpeechBubbleSize _speechBubbleSize = PetPreferences.Shared.SpeechBubbleSize;
        public SpeechBubbleSize SpeechBubbleSize
        {
            get => _speechBubbleSize;
            set
            {
                _speechBubbleSize = value;
                PetPreferences.Shared.SpeechBubbleSize = value;
                OnStatsChanged?.Invoke();
            }
        }

        private bool _isEdgeOnlyMode = PetPreferences.Shared.IsEdgeOnlyMode;
        public bool IsEdgeOnlyMode
        {
            get => _isEdgeOnlyMode;
            set
            {
                _isEdgeOnlyMode = value;
                PetPreferences.Shared.IsEdgeOnlyMode = value;
                if (value && (State == PetState.Swimming || State == PetState.Floating))
                {
                    PickNewSwimTarget();
                    State = PetState.Swimming;
                }
                OnStatsChanged?.Invoke();
            }
        }

        private bool _isMinimalistMode = PetPreferences.Shared.IsMinimalistMode;
        public bool IsMinimalistMode
        {
            get => _isMinimalistMode;
            set
            {
                _isMinimalistMode = value;
                PetPreferences.Shared.IsMinimalistMode = value;
                OnStatsChanged?.Invoke();
            }
        }

        private bool _isPowerSaverMode = PetPreferences.Shared.IsPowerSaverMode;
        public bool IsPowerSaverMode
        {
            get => _isPowerSaverMode;
            set
            {
                _isPowerSaverMode = value;
                PetPreferences.Shared.IsPowerSaverMode = value;
                OnStatsChanged?.Invoke();
            }
        }

        private bool _isActivityReactionsEnabled = PetPreferences.Shared.IsActivityReactionsEnabled;
        public bool IsActivityReactionsEnabled
        {
            get => _isActivityReactionsEnabled;
            set
            {
                _isActivityReactionsEnabled = value;
                PetPreferences.Shared.IsActivityReactionsEnabled = value;
                if (!value && State.Kind == PetStateKind.ActivityReaction)
                {
                    State = PetState.Swimming;
                    PickNewSwimTarget();
                }
                OnStatsChanged?.Invoke();
            }
        }

        public AppActivityKind? DetectedAppActivity { get; private set; }
        private double _nextActivityReactionTimer = RandRange(85, 150);
        private double _activityReactionDuration = 16.0;
        private int _currentEdgeIndex; // 0: bottom, 1: right, 2: top, 3: left

        // Entities
        public List<Particle> Particles { get; } = new();
        public List<FoodItem> Foods { get; } = new();
        public ToyPearl? ToyPearl { get; private set; }
        public PetSpeechBanner? SpeechBanner { get; set; }

        // V2 Activity & Focus / Break state
        public bool IsFocusModeActive { get; set; }
        public bool IsBreakModeActive { get; set; }
        private double _nextPageTurnTimer = 4.2;
        private double _pageTurnAnimTimer;
        private double _breakHeartTimer = 3.5;

        private int _totalBubblesPopped = PetPreferences.Shared.TotalBubblesPopped;
        public int TotalBubblesPopped
        {
            get => _totalBubblesPopped;
            private set { _totalBubblesPopped = value; PetPreferences.Shared.TotalBubblesPopped = value; }
        }

        private int _bestBubbleCombo = PetPreferences.Shared.BestBubbleCombo;
        public int BestBubbleCombo
        {
            get => _bestBubbleCombo;
            private set { _bestBubbleCombo = value; PetPreferences.Shared.BestBubbleCombo = value; }
        }

        public int CurrentBubbleCombo { get; private set; }
        private double _bubbleComboResetTimer;

        public event Action? OnStatsChanged;

        private static readonly AxoSpriteFrame[] SwimSequence =
        {
            AxoSpriteFrame.Swim0, AxoSpriteFrame.Swim1, AxoSpriteFrame.Swim2, AxoSpriteFrame.Swim3,
            AxoSpriteFrame.Swim4, AxoSpriteFrame.Swim5, AxoSpriteFrame.Swim6, AxoSpriteFrame.Swim7
        };

        public double ElapsedTime { get; private set; }
        private double _swimAnimPhase;
        private double _idleAnimPhase;
        private double _stateTimer;
        private double _idleSinceInteraction;
        private Point _swimTarget;
        private double _nextBubbleTimer = 3.0;
        private double _nextSleepZTimer = 1.6;
        private double _napMaxDuration = 95.0;
        private double _sleepBubblePopTimer;
        private bool _sleepHoverArmed;
        private double _blinkTimer = 3.8;
        private bool _isBlinking;
        private double _eatAnimTimer;
        private double _spinProgress;
        private double _bounceImpulse;
        private double _floatDurationTarget = 3.0;

        // Petting detection
        private Point? _lastHoverPoint;
        private double _pettingAccumulator;
        private double _pettedHoldTimer;
        private double _heartCooldown;

        // Dragging tracking
        private Vector _dragOffset;
        private Point _lastDragPosition;
        private Vector _dragVelocity;
        private double _smoothDragVx;
        private double _dragBubbleCooldown = 0.7;

        public PetSimulation(IEnumerable<Rect> screenBounds, double displayScale = 1.0)
        {
            DisplayScale = Math.Max(0.75, displayScale);
            var list = screenBounds.ToList();
            _screenBounds = list.Count > 0 ? list : new List<Rect> { new(0, 0, 1440, 900) };
            CurrentScreenIndex = 0;
            Bounds = _screenBounds[0];

            var start = new Point(Bounds.Left + Bounds.Width * 0.5, Bounds.Top + Bounds.Height * 0.5);
            Position = start;
            _swimTarget = start;

            if (IsAgingEnabled && LifeStage == AxoLifeStage.Egg)
            {
                State = PetState.Egg;
                if (StageThresholdSeconds > 60)
                {
                    StageThresholdSeconds = AxoLifeStage.Egg.RollRandomDurationSeconds();
                }
            }
            else
            {
                PickNewSwimTarget();
            }
        }

        public void UpdateScreenBounds(IEnumerable<Rect> newBounds, double displayScale)
        {
            DisplayScale = Math.Max(0.75, displayScale);
            var list = newBounds.ToList();
            _screenBounds = list.Count > 0 ? list : new List<Rect> { new(0, 0, 1440, 900) };
            if (CurrentScreenIndex >= _screenBounds.Count) CurrentScreenIndex = 0;
            Bounds = _screenBounds[CurrentScreenIndex];
            KeepWithinBounds();
        }

        public Size PetFrameSize
        {
            get
            {
                double stageMul = IsAgingEnabled ? LifeStage.ScaleMultiplier() : 1.0;
                double s = PetSize.PixelScale() * stageMul * DisplayScale;
                return new Size(PixelArtLibrary.SpriteWidth * s, PixelArtLibrary.SpriteHeight * s);
            }
        }

        public Rect PetHitRect
        {
            get
            {
                var sz = PetFrameSize;
                return new Rect(Position.X - sz.Width * 0.5, Position.Y - sz.Height * 0.5, sz.Width, sz.Height);
            }
        }

        public Rect? SpeechBannerHitRect
        {
            get
            {
                if (!AreSpeechBubblesEnabled || SpeechBanner == null) return null;
                double w = SpeechBubbleSize.Width() * DisplayScale;
                double h = SpeechBubbleSize.Height() * DisplayScale;
                double rawX = Position.X - w * 0.5;
                double clampedX = Math.Clamp(rawX, Bounds.Left + 8, Math.Max(Bounds.Left + 8, Bounds.Right - w - 8));

                // Windows Y-down: place above pet by default, flip below if near top edge!
                double aboveY = Position.Y - PetFrameSize.Height * 0.58 - h;
                double y = aboveY >= Bounds.Top + 8
                    ? aboveY
                    : Math.Min(Bounds.Bottom - h - 8, Position.Y + PetFrameSize.Height * 0.58);
                return new Rect(clampedX, y, w, h);
            }
        }

        public Rect ContentBoundingRect
        {
            get
            {
                var sz = PetFrameSize;
                double padX = sz.Width * 0.42 + 18 * DisplayScale;
                double padY = sz.Height * 0.52 + 18 * DisplayScale;
                var rect = new Rect(
                    Position.X - sz.Width * 0.5 - padX,
                    Position.Y - sz.Height * 0.5 - padY,
                    sz.Width + padX * 2,
                    sz.Height + padY * 2
                );
                double ePad = 28 * DisplayScale;
                foreach (var food in Foods)
                {
                    rect.Union(new Rect(food.Position.X - ePad, food.Position.Y - ePad, ePad * 2, ePad * 2));
                }
                if (ToyPearl != null)
                {
                    rect.Union(new Rect(ToyPearl.Position.X - ePad, ToyPearl.Position.Y - ePad, ePad * 2, ePad * 2));
                }
                foreach (var p in Particles)
                {
                    rect.Union(new Rect(p.Position.X - ePad, p.Position.Y - ePad, ePad * 2, ePad * 2));
                }
                if (SpeechBannerHitRect is Rect bRect)
                {
                    bRect.Inflate(6 * DisplayScale, 6 * DisplayScale);
                    rect.Union(bRect);
                }
                return rect;
            }
        }

        public RenderSignature CurrentRenderSignature
        {
            get
            {
                int eqHash = 0;
                bool animCos = false;
                foreach (var (slot, cos) in EquippedCosmetics)
                {
                    eqHash ^= ((int)slot * 31) ^ cos.FrameIndex();
                    if (!IsMinimalistMode && !IsPowerSaverMode &&
                        (cos == AxoCosmetic.AngelWings || cos == AxoCosmetic.CosmicAura || cos == AxoCosmetic.SolarAmulet))
                    {
                        animCos = true;
                    }
                }
                return new RenderSignature(
                    Px: (int)Math.Round(Position.X * 2.0),
                    Py: (int)Math.Round(Position.Y * 2.0),
                    Frame: CurrentSpriteFrame,
                    Flipped: ShouldFlipHorizontally,
                    Rot: (int)Math.Round(RotationAngle * 100.0),
                    Sx: (int)Math.Round(VisualScaleX * 100.0),
                    Sy: (int)Math.Round(VisualScaleY * 100.0),
                    Size: PetSize,
                    Stage: LifeStage,
                    Morph: Morph,
                    EquippedCount: EquippedCosmetics.Count,
                    EquippedHash: eqHash,
                    HasAnimatedCosmetic: animCos,
                    EntityCount: Particles.Count + Foods.Count + (ToyPearl == null ? 0 : 1),
                    BannerText: AreSpeechBubblesEnabled ? SpeechBanner?.Text : null,
                    BannerSize: SpeechBubbleSize
                );
            }
        }

        public bool PrefersLowPowerFrameRate
        {
            get
            {
                if (Foods.Count > 0 || ToyPearl != null || Particles.Count > 0 ||
                    _isCrossingScreens || _borderCrossAnimTimer > 0 || _turnTimer > 0 ||
                    _swimTransitionTimer > 0 || _sleepBubblePopTimer > 0)
                {
                    return false;
                }
                return State.Kind switch
                {
                    PetStateKind.Sleeping or PetStateKind.Egg or PetStateKind.FocusReading or PetStateKind.BreakRelax or PetStateKind.ActivityReaction => true,
                    PetStateKind.Floating => IsMinimalistMode || (Math.Abs(Velocity.X) < 8 && Math.Abs(Velocity.Y) < 8),
                    _ => false
                };
            }
        }

        public bool ShouldFlipHorizontally
        {
            get
            {
                if (State == PetState.Egg || _isDraggingEgg || State == PetState.AscendingToLagoon || _borderCrossAnimTimer > 0)
                {
                    return false;
                }
                if (_turnTimer > 0 && State != PetState.Dragged && State != PetState.Sleeping && State != PetState.HappySpin)
                {
                    return false;
                }
                return FacingRight;
            }
        }

        public AxoSpriteFrame CurrentSpriteFrame
        {
            get
            {
                if (State == PetState.Egg || _isDraggingEgg)
                {
                    if (_eggHatchingTimer > 0) return AxoSpriteFrame.EggCrack;
                    return ((int)(ElapsedTime * (_isDraggingEgg ? 4.5 : 2.2)) % 2) == 0 ? AxoSpriteFrame.Egg0 : AxoSpriteFrame.Egg1;
                }
                if (State == PetState.AscendingToLagoon)
                {
                    return ((int)(ElapsedTime * 5.0) % 2) == 0 ? AxoSpriteFrame.Wave0 : AxoSpriteFrame.Wave1;
                }
                if (_eatAnimTimer > 0) return AxoSpriteFrame.Eat0;
                if (_borderCrossAnimTimer > 0)
                {
                    return ((int)(ElapsedTime * 6.0) % 2) == 0 ? AxoSpriteFrame.Wave0 : AxoSpriteFrame.Wave1;
                }
                if (_turnTimer > 0 && State != PetState.Dragged && State != PetState.Sleeping && State != PetState.HappySpin)
                {
                    double progress = 1.0 - (_turnTimer / TurnDuration);
                    if (_turningToRight)
                    {
                        if (progress < 0.33) return AxoSpriteFrame.TurnLeft3Q;
                        if (progress < 0.67) return AxoSpriteFrame.TurnFront;
                        return AxoSpriteFrame.TurnRight3Q;
                    }
                    else
                    {
                        if (progress < 0.33) return AxoSpriteFrame.TurnRight3Q;
                        if (progress < 0.67) return AxoSpriteFrame.TurnFront;
                        return AxoSpriteFrame.TurnLeft3Q;
                    }
                }
                if (_swimTransitionTimer > 0 && (State == PetState.Swimming || State == PetState.ChasingFood || State == PetState.Floating))
                {
                    double progress = 1.0 - (_swimTransitionTimer / SwimTransitionDuration);
                    return _transitioningToSwim
                        ? (progress < 0.5 ? AxoSpriteFrame.Transition0 : AxoSpriteFrame.Transition1)
                        : (progress < 0.5 ? AxoSpriteFrame.Transition1 : AxoSpriteFrame.Transition0);
                }

                switch (State.Kind)
                {
                    case PetStateKind.Dragged:
                    {
                        AxoSpriteFrame[] seq = { AxoSpriteFrame.Dragged0, AxoSpriteFrame.Dragged1, AxoSpriteFrame.Dragged2, AxoSpriteFrame.Dragged3 };
                        return seq[(int)(ElapsedTime * 5.8) % seq.Length];
                    }
                    case PetStateKind.Sleeping:
                        if (_sleepBubblePopTimer > 0)
                        {
                            return _sleepBubblePopTimer > 0.18 ? AxoSpriteFrame.SleepPop0 : AxoSpriteFrame.SleepPop1;
                        }
                        return ((int)(ElapsedTime * 1.4) % 2) == 0 ? AxoSpriteFrame.Sleep0 : AxoSpriteFrame.Sleep1;

                    case PetStateKind.Petted:
                    case PetStateKind.HappySpin:
                        return ((int)(ElapsedTime * 7.5) % 2) == 0 ? AxoSpriteFrame.Happy0 : AxoSpriteFrame.Happy1;

                    case PetStateKind.FocusReading:
                        if (_pageTurnAnimTimer > 0)
                        {
                            return _pageTurnAnimTimer > 0.35 ? AxoSpriteFrame.ReadTurn0 : AxoSpriteFrame.ReadTurn1;
                        }
                        return _isBlinking ? AxoSpriteFrame.Read1 : AxoSpriteFrame.Read0;

                    case PetStateKind.BreakRelax:
                        return ((int)(ElapsedTime * 2.2) % 2) == 0 ? AxoSpriteFrame.BreakChill0 : AxoSpriteFrame.BreakChill1;

                    case PetStateKind.Floating:
                        if (IsCareSystemEnabled)
                        {
                            if (CurrentMood == AxoMood.Hungry)
                                return ((int)(ElapsedTime * 2.6) % 2) == 0 ? AxoSpriteFrame.MoodHungry0 : AxoSpriteFrame.MoodHungry1;
                            if (CurrentMood == AxoMood.Sulky)
                                return ((int)(ElapsedTime * 2.2) % 2) == 0 ? AxoSpriteFrame.MoodSulky0 : AxoSpriteFrame.MoodSulky1;
                        }
                        if (_isBlinking) return AxoSpriteFrame.Blink;
                        AxoSpriteFrame[] idleSeq = { AxoSpriteFrame.Idle0, AxoSpriteFrame.Idle1, AxoSpriteFrame.Idle0, AxoSpriteFrame.Idle3 };
                        return idleSeq[(int)_idleAnimPhase % idleSeq.Length];

                    case PetStateKind.Swimming:
                    case PetStateKind.ChasingFood:
                    case PetStateKind.ChasingToy:
                        if (IsCareSystemEnabled && State == PetState.Swimming)
                        {
                            if (CurrentMood == AxoMood.Hungry && ((int)(ElapsedTime * 0.7) % 3) == 0)
                                return ((int)(ElapsedTime * 3.0) % 2) == 0 ? AxoSpriteFrame.MoodHungry0 : AxoSpriteFrame.MoodHungry1;
                            if (CurrentMood == AxoMood.Sulky && ((int)(ElapsedTime * 0.7) % 3) == 0)
                                return ((int)(ElapsedTime * 2.5) % 2) == 0 ? AxoSpriteFrame.MoodSulky0 : AxoSpriteFrame.MoodSulky1;
                        }
                        if (_isBlinking) return AxoSpriteFrame.Blink;
                        return SwimSequence[(int)_swimAnimPhase % SwimSequence.Length];

                    case PetStateKind.ActivityReaction:
                        return State.Activity switch
                        {
                            AppActivityKind.Gaming => ((int)(ElapsedTime * 4.5) % 2) == 0 ? AxoSpriteFrame.Gaming0 : AxoSpriteFrame.Gaming1,
                            AppActivityKind.Reading => _pageTurnAnimTimer > 0
                                ? (_pageTurnAnimTimer > 0.14 ? AxoSpriteFrame.ReadTurn0 : AxoSpriteFrame.ReadTurn1)
                                : (((int)(ElapsedTime * 1.4) % 2) == 0 ? AxoSpriteFrame.Read0 : AxoSpriteFrame.Read1),
                            AppActivityKind.Coding => ((int)(ElapsedTime * 5.0) % 2) == 0 ? AxoSpriteFrame.Coding0 : AxoSpriteFrame.Coding1,
                            AppActivityKind.Music => ((int)(ElapsedTime * 3.2) % 2) == 0 ? AxoSpriteFrame.Music0 : AxoSpriteFrame.Music1,
                            AppActivityKind.Creative => ((int)(ElapsedTime * 3.0) % 2) == 0 ? AxoSpriteFrame.Creative0 : AxoSpriteFrame.Creative1,
                            _ => AxoSpriteFrame.Idle0
                        };

                    default:
                        return AxoSpriteFrame.Idle0;
                }
            }
        }

        // MARK: - Mode Switches & Persistence

        public void SetMinimalistMode(bool enabled)
        {
            IsMinimalistMode = enabled;
            if (enabled)
            {
                IsCareSystemEnabled = false;
                SetAgingEnabled(false);
                AreSpeechBubblesEnabled = false;
                IsActivityReactionsEnabled = false;
                SpeechBanner = null;
                _borderCrossAnimTimer = 0;
                _isCrossingScreens = false;
                if (State == PetState.Sleeping || State == PetState.Egg || State == PetState.AscendingToLagoon ||
                    State == PetState.HappySpin || State == PetState.Swimming || State.Kind == PetStateKind.ActivityReaction)
                {
                    State = PetState.Floating;
                    _stateTimer = 0;
                    Velocity = new Vector(0, 0);
                }
            }
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public void SetAgingEnabled(bool enabled)
        {
            if (enabled == IsAgingEnabled) return;
            IsAgingEnabled = enabled;
            if (enabled)
            {
                LifeStage = AxoLifeStage.Egg;
                StageAgeSeconds = 0;
                StageThresholdSeconds = AxoLifeStage.Egg.RollRandomDurationSeconds();
                _eggHatchingTimer = 0;
                IsFocusModeActive = false;
                IsBreakModeActive = false;
                State = PetState.Egg;
                Velocity = new Vector(0, 0);
                SpawnBubbleBurst(5);
                SpeechBanner = new PetSpeechBanner { Text = "🥚 Un œuf apparaît !", RemainingTime = 3.5 };
            }
            else
            {
                _isDraggingEgg = false;
                _eggHatchingTimer = 0;
                if (State == PetState.Egg || State == PetState.AscendingToLagoon)
                {
                    State = PetState.Swimming;
                    PickNewSwimTarget();
                }
            }
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public void ResetAllProgressToZero()
        {
            var prefs = PetPreferences.Shared;
            prefs.DiscoveredMorphs = new HashSet<AxoMorph> { AxoMorph.Leucistic };
            prefs.BestiaryCompletionClaimed = false;
            Morph = AxoMorph.Leucistic;
            PetName = "AxoPet";
            Generation = 1;
            Personality = AxoPersonalityExtensions.Random();
            Hunger = 90;
            Happiness = 90;
            Shells = AxoEconomy.StartingShells;
            OwnedCosmetics = new HashSet<AxoCosmetic>();
            EquippedCosmetics = new Dictionary<CosmeticSlot, AxoCosmetic>();
            _passiveShellTimer = 0;
            TotalBubblesPopped = 0;
            BestBubbleCombo = 0;
            CurrentBubbleCombo = 0;
            StageAgeSeconds = 0;
            _eggHatchingTimer = 0;
            _isDraggingEgg = false;
            IsFocusModeActive = false;
            IsBreakModeActive = false;
            _isCrossingScreens = false;
            _borderCrossAnimTimer = 0;
            ToyPearl = null;
            Foods.Clear();

            if (IsAgingEnabled)
            {
                LifeStage = AxoLifeStage.Egg;
                StageThresholdSeconds = AxoLifeStage.Egg.RollRandomDurationSeconds();
                State = PetState.Egg;
                Velocity = new Vector(0, 0);
            }
            else
            {
                LifeStage = AxoLifeStage.Adult;
                StageThresholdSeconds = AxoLifeStage.Adult.RollRandomDurationSeconds();
                State = PetState.Swimming;
                PickNewSwimTarget();
            }

            SpeechBanner = new PetSpeechBanner { Text = "✨ Nouveau départ !", RemainingTime = 3.0 };
            SpawnBubbleBurst(5);
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public void SaveStateNow()
        {
            var prefs = PetPreferences.Shared;
            prefs.IsCareSystemEnabled = IsCareSystemEnabled;
            prefs.IsAgingEnabled = IsAgingEnabled;
            prefs.Personality = Personality;
            prefs.PetName = PetName;
            prefs.Morph = Morph;
            prefs.LifeStage = LifeStage;
            prefs.StageAgeSeconds = StageAgeSeconds;
            prefs.StageThresholdSeconds = StageThresholdSeconds;
            prefs.Generation = Generation;
            prefs.Hunger = Hunger;
            prefs.Happiness = Happiness;
            prefs.Shells = Shells;
            prefs.OwnedCosmetics = OwnedCosmetics;
            prefs.EquippedCosmetics = EquippedCosmetics;
            prefs.Save();
        }

        // MARK: - Main Simulation Tick

        public void Update(double dt, Point mousePx, bool canInteract)
        {
            double clampedDt = Math.Min(dt, IsPowerSaverMode ? 0.16 : 0.05);
            ElapsedTime += clampedDt;
            _stateTimer += clampedDt;
            _idleSinceInteraction += clampedDt;
            _heartCooldown = Math.Max(0, _heartCooldown - clampedDt);
            _eatAnimTimer = Math.Max(0, _eatAnimTimer - clampedDt);
            _turnTimer = Math.Max(0, _turnTimer - clampedDt);
            _swimTransitionTimer = Math.Max(0, _swimTransitionTimer - clampedDt);

            if (_previewDraggedTimer > 0)
            {
                _previewDraggedTimer = Math.Max(0, _previewDraggedTimer - clampedDt);
                if (_previewDraggedTimer == 0 && State == PetState.Dragged)
                {
                    State = PetState.Swimming;
                    PickNewSwimTarget();
                }
            }

            UpdateCurrentScreenIndex();

            if (_borderCrossAnimTimer > 0)
            {
                _borderCrossAnimTimer = Math.Max(0, _borderCrossAnimTimer - clampedDt);
            }

            // Primary-screen preference: mostly on screen 0, brief playful visits to secondary screens
            if (!IsMinimalistMode && _screenBounds.Count > 1 && !IsFocusModeActive && !IsBreakModeActive &&
                !IsFollowCursor && State != PetState.Dragged && State != PetState.Sleeping)
            {
                if (CurrentScreenIndex == 0)
                {
                    _secondaryScreenStayTimer = 0;
                    if (!_isCrossingScreens)
                    {
                        _nextScreenHopTimer -= clampedDt;
                        if (_nextScreenHopTimer <= 0)
                        {
                            _nextScreenHopTimer = RandRange(570, 630);
                            TriggerPlayfulScreenHop();
                        }
                    }
                }
                else if (!_isCrossingScreens)
                {
                    _secondaryScreenStayTimer += clampedDt;
                    if (_secondaryScreenStayTimer >= _secondaryScreenStayLimit)
                    {
                        _secondaryScreenStayTimer = 0;
                        _secondaryScreenStayLimit = RandRange(13, 18);
                        ReturnToPrimaryScreen();
                    }
                }
            }

            double speed = Velocity.Length / DisplayScale;
            double swimFps = Math.Clamp(6.5 + speed * 0.036, 6.5, 12.5);
            _swimAnimPhase += clampedDt * swimFps;
            _idleAnimPhase += clampedDt * 2.8;

            UpdateBlink(clampedDt);
            UpdateParticles(clampedDt);
            UpdateFoods(clampedDt);
            UpdateToyPearl(clampedDt);
            UpdateSpeechAndCombo(clampedDt);
            UpdateCareAndAging(clampedDt, mousePx);
            UpdateMorphAura(clampedDt);

            if (State == PetState.Egg || State == PetState.AscendingToLagoon)
            {
                UpdateSpecialLifeStates(clampedDt);
                UpdateVisualTransforms(clampedDt);
                KeepWithinBounds();
                return;
            }

            if (canInteract && State != PetState.Dragged && State != PetState.Sleeping)
            {
                DetectPetting(mousePx, clampedDt);
            }
            else
            {
                _lastHoverPoint = null;
            }

            if (Foods.Count > 0 && State != PetState.Dragged && State != PetState.HappySpin)
            {
                State = PetState.ChasingFood;
                _idleSinceInteraction = 0;
            }
            else if (ToyPearl != null && State != PetState.Dragged && State != PetState.HappySpin && State != PetState.ChasingFood)
            {
                State = PetState.ChasingToy;
                _idleSinceInteraction = 0;
            }
            else if (State != PetState.Dragged && State != PetState.HappySpin && State != PetState.Petted)
            {
                if (IsFocusModeActive)
                {
                    if (State != PetState.FocusReading)
                    {
                        var corner = FocusCornerPosition;
                        if ((corner - Position).Length <= 10 * DisplayScale)
                        {
                            Position = corner;
                            Velocity = new Vector(0, 0);
                            RotationAngle = 0;
                            FacingRight = false;
                            _turnTimer = 0;
                            _swimTransitionTimer = 0;
                            State = PetState.FocusReading;
                            _stateTimer = 0;
                        }
                        else
                        {
                            State = PetState.Swimming;
                        }
                    }
                }
                else if (IsBreakModeActive)
                {
                    if (State != PetState.BreakRelax)
                    {
                        State = PetState.BreakRelax;
                        _stateTimer = 0;
                        Velocity = new Vector(0, 0);
                    }
                }
                else if (State == PetState.FocusReading || State == PetState.BreakRelax)
                {
                    State = PetState.Swimming;
                    _stateTimer = 0;
                    PickNewSwimTarget();
                }
            }

            switch (State.Kind)
            {
                case PetStateKind.Dragged:
                {
                    double decay = Math.Pow(0.015, clampedDt);
                    _smoothDragVx *= decay;
                    _dragVelocity = new Vector(_dragVelocity.X * decay, _dragVelocity.Y * decay);

                    double targetTilt = Math.Clamp((_smoothDragVx / DisplayScale) * 0.0005, -0.24, 0.24);
                    double gentleSway = Math.Sin(ElapsedTime * 3.8) * 0.03;
                    RotationAngle += (targetTilt + gentleSway - RotationAngle) * Math.Min(1.0, clampedDt * 10.0);

                    _dragBubbleCooldown -= clampedDt;
                    if (_dragBubbleCooldown <= 0)
                    {
                        _dragBubbleCooldown = RandRange(1.1, 1.9);
                        SpawnBubble(MouthPosition());
                    }
                    break;
                }

                case PetStateKind.HappySpin:
                {
                    _spinProgress += clampedDt / 0.62;
                    double eased = _spinProgress * _spinProgress * (3.0 - 2.0 * _spinProgress);
                    RotationAngle = eased * (Math.PI * 2.0) * (FacingRight ? 1.0 : -1.0);
                    Position = new Point(Position.X, Position.Y - Math.Sin(_spinProgress * Math.PI) * 0.7 * DisplayScale);
                    if (_spinProgress >= 1.0)
                    {
                        RotationAngle = 0;
                        _spinProgress = 0;
                        State = PetState.Swimming;
                        PickNewSwimTarget();
                    }
                    break;
                }

                case PetStateKind.Petted:
                {
                    _pettedHoldTimer -= clampedDt;
                    double decay = Math.Pow(0.08, clampedDt);
                    Velocity = new Vector(Velocity.X * decay, Velocity.Y * decay);
                    Position = new Point(
                        Position.X + Velocity.X * clampedDt,
                        Position.Y + (Velocity.Y + Math.Sin(ElapsedTime * 7.5) * 16 * DisplayScale) * clampedDt
                    );
                    RotationAngle = Math.Sin(ElapsedTime * 9.0) * 0.07;
                    if (_pettedHoldTimer <= 0)
                    {
                        EnterFloatingState();
                    }
                    break;
                }

                case PetStateKind.Sleeping:
                {
                    if (_sleepBubblePopTimer > 0)
                    {
                        _sleepBubblePopTimer = Math.Max(0, _sleepBubblePopTimer - clampedDt);
                        if (_sleepBubblePopTimer == 0) WakeUp();
                        break;
                    }

                    if (canInteract)
                    {
                        var hit = PetHitRect;
                        hit.Inflate(6 * DisplayScale, 6 * DisplayScale);
                        if (!hit.Contains(mousePx))
                        {
                            _sleepHoverArmed = true;
                        }
                        else if (_sleepHoverArmed)
                        {
                            TriggerSleepBubblePop();
                            break;
                        }
                    }

                    double decay = Math.Pow(0.15, clampedDt);
                    Velocity = new Vector(Velocity.X * decay, Velocity.Y * decay);
                    Position = new Point(
                        Position.X + Velocity.X * clampedDt,
                        Position.Y + Math.Sin(ElapsedTime * 1.35) * 7 * DisplayScale * clampedDt
                    );
                    RotationAngle = Math.Sin(ElapsedTime * 1.05) * 0.025;

                    _nextSleepZTimer -= clampedDt;
                    if (_nextSleepZTimer <= 0)
                    {
                        _nextSleepZTimer = RandRange(1.9, 2.8);
                        SpawnSleepZ();
                    }

                    if (_stateTimer >= _napMaxDuration)
                    {
                        WakeUp();
                        SpeechBanner = new PetSpeechBanner { Text = "✨ Bien dormi !", RemainingTime = 2.6 };
                    }
                    break;
                }

                case PetStateKind.ChasingFood:
                {
                    var nearest = NearestFood();
                    if (nearest == null)
                    {
                        State = PetState.Swimming;
                        PickNewSwimTarget();
                        break;
                    }
                    double foodSpeed = ((IsCareSystemEnabled && Personality == AxoPersonality.Foodie) ? 250 : 215) * DisplayScale;
                    SteerToward(nearest.Position, foodSpeed, 5.5, clampedDt);
                    if ((nearest.Position - Position).Length < PetFrameSize.Width * 0.36)
                    {
                        Foods.Remove(nearest);
                        _eatAnimTimer = 0.42;
                        _bounceImpulse = 0.16;
                        SoundManager.Shared.Play(AxoSoundEffect.Eat);
                        if (IsCareSystemEnabled)
                        {
                            double prevHunger = Hunger;
                            double prevHappy = Happiness;
                            Hunger = Math.Min(100, Hunger + 35);
                            Happiness = Math.Min(100, Happiness + (Personality == AxoPersonality.Foodie ? 20 : 12));
                            int reward = AxoEconomy.FeedReward(Hunger - prevHunger, Happiness - prevHappy);
                            if (reward > 0)
                            {
                                EarnShells(reward);
                                SpeechBanner ??= new PetSpeechBanner { Text = $"🦐 Miam ! +{reward} 🐚", RemainingTime = 2.0 };
                            }
                            OnStatsChanged?.Invoke();
                        }
                        SpawnHeartBurst(2);
                        SpawnBubble(MouthPosition());
                        if (Foods.Count == 0)
                        {
                            EnterFloatingState();
                        }
                    }
                    break;
                }

                case PetStateKind.ChasingToy:
                {
                    if (ToyPearl == null)
                    {
                        State = PetState.Swimming;
                        PickNewSwimTarget();
                        break;
                    }
                    SteerToward(ToyPearl.Position, 235 * DisplayScale, 6.2, clampedDt);
                    if ((ToyPearl.Position - Position).Length < PetFrameSize.Width * 0.42)
                    {
                        ToyPearl.HitsByPet += 1;
                        double launchDirX = FacingRight ? 1.0 : -1.0;
                        // Windows Y-down: upward bounce is negative Vy!
                        ToyPearl.Velocity = new Vector(
                            launchDirX * RandRange(210, 310) * DisplayScale,
                            -RandRange(170, 280) * DisplayScale
                        );
                        _bounceImpulse = 0.14;
                        SoundManager.Shared.Play(AxoSoundEffect.PearlBoop);
                        SpawnHeartBurst(1);
                        SpawnBubbleBurst(2);
                        if (ToyPearl.HitsByPet >= 5)
                        {
                            Particles.Add(new Particle { Kind = ParticleKind.PopBurst, Position = ToyPearl.Position, Velocity = new Vector(0, 0), Lifetime = 0.35 });
                            SpawnHeartBurst(3);
                            ToyPearl = null;
                            State = PetState.HappySpin;
                            _spinProgress = 0;
                        }
                    }
                    break;
                }

                case PetStateKind.FocusReading:
                {
                    var corner = FocusCornerPosition;
                    double blend = Math.Min(1.0, clampedDt * 8.0);
                    Position = new Point(
                        Position.X + (corner.X - Position.X) * blend,
                        Position.Y + (corner.Y - Position.Y) * blend
                    );
                    Velocity = new Vector(0, 0);
                    RotationAngle = 0;
                    FacingRight = false;

                    if (_pageTurnAnimTimer > 0)
                    {
                        _pageTurnAnimTimer = Math.Max(0, _pageTurnAnimTimer - clampedDt);
                    }
                    else
                    {
                        _nextPageTurnTimer -= clampedDt;
                        if (_nextPageTurnTimer <= 0)
                        {
                            _pageTurnAnimTimer = 0.70;
                            _nextPageTurnTimer = RandRange(4.5, 7.5);
                        }
                    }
                    break;
                }

                case PetStateKind.BreakRelax:
                {
                    double chillTargetY = Math.Clamp(Bounds.Bottom - Bounds.Height * 0.28, Bounds.Top + 120 * DisplayScale, Bounds.Bottom - 120 * DisplayScale);
                    double chillTargetX = Bounds.Right - PetFrameSize.Width * 1.15;
                    double blend = Math.Min(1.0, clampedDt * 1.4);
                    Position = new Point(
                        Position.X + (chillTargetX - Position.X) * blend,
                        Position.Y + (chillTargetY - Position.Y) * blend + Math.Sin(ElapsedTime * 2.2) * 12 * DisplayScale * clampedDt
                    );
                    Velocity = new Vector(0, 0);
                    RotationAngle = Math.Sin(ElapsedTime * 1.8) * 0.04;
                    FacingRight = false;

                    _breakHeartTimer -= clampedDt;
                    if (_breakHeartTimer <= 0)
                    {
                        _breakHeartTimer = RandRange(3.2, 5.2);
                        if (Random.Shared.Next(2) == 0) SpawnBubble(MouthPosition());
                        else SpawnHeartBurst(1);
                    }
                    break;
                }

                case PetStateKind.Floating:
                {
                    if (IsFollowCursor)
                    {
                        if ((mousePx - Position).Length > 95 * DisplayScale)
                        {
                            State = PetState.Swimming;
                            _stateTimer = 0;
                            break;
                        }
                    }
                    double decay = Math.Pow(0.18, clampedDt);
                    Velocity = new Vector(Velocity.X * decay, Velocity.Y * decay);
                    Position = new Point(
                        Position.X + Velocity.X * clampedDt,
                        Position.Y + (Velocity.Y + Math.Sin(ElapsedTime * 2.3) * 11 * DisplayScale) * clampedDt
                    );
                    RotationAngle *= Math.Pow(0.05, clampedDt);

                    if (_stateTimer > _floatDurationTarget)
                    {
                        State = PetState.Swimming;
                        _stateTimer = 0;
                        PickNewSwimTarget();
                    }
                    MaybeSpawnAmbientBubble(clampedDt);
                    CheckAutoSleep();
                    break;
                }

                case PetStateKind.Swimming:
                {
                    if (IsFocusModeActive)
                    {
                        var corner = FocusCornerPosition;
                        SteerToward(corner, 135 * DisplayScale, 4.0, clampedDt);
                        if ((corner - Position).Length <= 10 * DisplayScale)
                        {
                            Position = corner;
                            Velocity = new Vector(0, 0);
                            RotationAngle = 0;
                            FacingRight = false;
                            _turnTimer = 0;
                            _swimTransitionTimer = 0;
                            State = PetState.FocusReading;
                            _stateTimer = 0;
                        }
                    }
                    else if (IsFollowCursor)
                    {
                        var diff = mousePx - Position;
                        double dist = diff.Length;
                        if (dist > 78 * DisplayScale)
                        {
                            var target = new Point(
                                mousePx.X - (diff.X / dist) * 65 * DisplayScale,
                                mousePx.Y - (diff.Y / dist) * 65 * DisplayScale
                            );
                            SteerToward(target, 160 * DisplayScale, 4.0, clampedDt);
                        }
                        else
                        {
                            EnterFloatingState();
                        }
                    }
                    else if (_borderCrossAnimTimer > 0)
                    {
                        double decay = Math.Pow(0.06, clampedDt);
                        Velocity = new Vector(Velocity.X * decay, Velocity.Y * decay);
                        Position = new Point(
                            Position.X + Velocity.X * clampedDt,
                            Position.Y + (Velocity.Y + Math.Sin(ElapsedTime * 3.5) * 10 * DisplayScale) * clampedDt
                        );
                        RotationAngle *= Math.Pow(0.05, clampedDt);
                    }
                    else
                    {
                        double moodSpeedMul = 1.0;
                        if (IsCareSystemEnabled)
                        {
                            moodSpeedMul = CurrentMood switch
                            {
                                AxoMood.Ecstatic => 1.18,
                                AxoMood.Hungry => 0.78,
                                AxoMood.Sulky => 0.65,
                                _ => 1.0
                            };
                            moodSpeedMul *= Personality switch
                            {
                                AxoPersonality.Curious => 1.14,
                                AxoPersonality.Playful => 1.10,
                                AxoPersonality.Dreamy => 0.72,
                                AxoPersonality.Cuddly => 0.92,
                                _ => 1.0
                            };
                        }
                        double baseSpeed = (_isCrossingScreens ? 155 : (IsMinimalistMode ? 42 : (IsFocusModeActive ? 54 : 92 * moodSpeedMul))) * DisplayScale;
                        double resp = _isCrossingScreens ? 3.5 : (IsMinimalistMode ? 1.6 : 2.3);
                        SteerToward(_swimTarget, baseSpeed, resp, clampedDt);

                        double dist = (_swimTarget - Position).Length;
                        double maxSwimTime = _isCrossingScreens ? 24.0 : 11.0;
                        if (dist < 28 * DisplayScale || _stateTimer > maxSwimTime)
                        {
                            _isCrossingScreens = false;
                            EnterFloatingState();
                        }
                    }
                    MaybeSpawnAmbientBubble(clampedDt);
                    CheckAutoSleep();
                    MaybeTriggerContextualActivity(clampedDt);
                    break;
                }

                case PetStateKind.ActivityReaction:
                {
                    var kind = State.Activity ?? AppActivityKind.Reading;
                    double decay = Math.Pow(0.08, clampedDt);
                    Velocity = new Vector(Velocity.X * decay, Velocity.Y * decay);
                    double bobSpeed = kind == AppActivityKind.Music ? 3.2 : 1.7;
                    double bobAmp = (kind == AppActivityKind.Music ? 9.0 : 4.5) * DisplayScale;
                    Position = new Point(
                        Position.X + Velocity.X * clampedDt,
                        Position.Y + (Velocity.Y + Math.Sin(ElapsedTime * bobSpeed) * bobAmp) * clampedDt
                    );
                    double targetAngle = kind == AppActivityKind.Music ? Math.Sin(ElapsedTime * 3.2) * 0.08 : 0.0;
                    RotationAngle += (targetAngle - RotationAngle) * Math.Min(1.0, clampedDt * 7.0);

                    if (kind == AppActivityKind.Reading)
                    {
                        if (_pageTurnAnimTimer > 0)
                        {
                            _pageTurnAnimTimer = Math.Max(0, _pageTurnAnimTimer - clampedDt);
                        }
                        else
                        {
                            _nextPageTurnTimer -= clampedDt;
                            if (_nextPageTurnTimer <= 0)
                            {
                                _pageTurnAnimTimer = 0.28;
                                _nextPageTurnTimer = RandRange(3.5, 6.0);
                            }
                        }
                    }

                    if (_stateTimer >= _activityReactionDuration)
                    {
                        State = PetState.Swimming;
                        _stateTimer = 0;
                        PickNewSwimTarget();
                        OnStatsChanged?.Invoke();
                    }
                    break;
                }
            }

            if (State != _lastMotionState)
            {
                bool wasSwimming = _lastMotionState == PetState.Swimming || _lastMotionState == PetState.ChasingFood;
                bool isNowSwimming = State == PetState.Swimming || State == PetState.ChasingFood;
                if (!wasSwimming && isNowSwimming && _lastMotionState == PetState.Floating)
                {
                    _transitioningToSwim = true;
                    _swimTransitionTimer = SwimTransitionDuration;
                }
                else if (wasSwimming && State == PetState.Floating)
                {
                    _transitioningToSwim = false;
                    _swimTransitionTimer = SwimTransitionDuration;
                }
                _lastMotionState = State;
            }

            UpdateVisualTransforms(clampedDt);
            KeepWithinBounds();
        }

        private void EnterFloatingState()
        {
            State = PetState.Floating;
            _stateTimer = 0;
            double baseFloat = IsMinimalistMode ? RandRange(6.5, 12.0) : (IsFocusModeActive ? RandRange(4.0, 7.0) : RandRange(2.0, 4.0));
            double mul = (IsCareSystemEnabled && Personality == AxoPersonality.Dreamy) ? 1.85 : ((IsCareSystemEnabled && Personality == AxoPersonality.Curious) ? 0.65 : 1.0);
            _floatDurationTarget = baseFloat * mul;
        }

        private void UpdateVisualTransforms(double dt)
        {
            if (IsPowerSaverMode)
            {
                _bounceImpulse = 0;
                VisualScaleX = 1.0;
                VisualScaleY = 1.0;
                return;
            }

            _bounceImpulse *= Math.Pow(0.008, dt);
            double targetSX = 1.0 + _bounceImpulse;
            double targetSY = 1.0 - _bounceImpulse * 0.85;

            switch (State.Kind)
            {
                case PetStateKind.Dragged:
                    targetSX = 0.97;
                    targetSY = 1.03;
                    break;
                case PetStateKind.Petted:
                {
                    double pulse = Math.Sin(ElapsedTime * 11.0) * 0.055;
                    targetSX = 1.05 + pulse;
                    targetSY = 0.95 - pulse;
                    break;
                }
                case PetStateKind.Sleeping:
                {
                    double breath = Math.Sin(ElapsedTime * 1.8) * 0.025;
                    targetSX = 1.0 + breath;
                    targetSY = 1.0 - breath * 0.7;
                    break;
                }
                case PetStateKind.ActivityReaction:
                    if (State.Activity == AppActivityKind.Music)
                    {
                        double groove = Math.Sin(ElapsedTime * 6.4) * 0.035;
                        targetSX = 1.0 + groove;
                        targetSY = 1.0 - groove * 0.8;
                    }
                    else if (State.Activity == AppActivityKind.Gaming)
                    {
                        double hype = Math.Sin(ElapsedTime * 9.0) * 0.022;
                        targetSX = 1.0 + hype;
                        targetSY = 1.0 - hype * 0.7;
                    }
                    break;
            }

            double blend = Math.Min(1.0, dt * 12.0);
            VisualScaleX += (targetSX - VisualScaleX) * blend;
            VisualScaleY += (targetSY - VisualScaleY) * blend;
        }

        // MARK: - Direct User Interactions

        public bool IsPointInteractive(Point point)
        {
            if (SpeechBannerHitRect is Rect bRect && bRect.Contains(point)) return true;

            var hit = PetHitRect;
            hit.Inflate(8 * DisplayScale, 8 * DisplayScale);
            if (hit.Contains(point)) return true;

            foreach (var p in Particles)
            {
                if (p.IsBubble && (p.Position - point).Length <= (p.BubbleRadius + 8) * DisplayScale)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryDismissSpeechBanner(Point point)
        {
            if (SpeechBanner == null || SpeechBannerHitRect is not Rect rect || !rect.Contains(point))
            {
                return false;
            }
            if (SpeechBanner.IsHydrationReminder)
            {
                SpeechBanner = new PetSpeechBanner { Text = "Bravo ! 💧✨", RemainingTime = 2.2 };
                TriggerHappySpin();
            }
            else
            {
                SpeechBanner = null;
            }
            return true;
        }

        public bool TryPopBubble(Point point)
        {
            int idx = Particles.FindIndex(p => p.IsBubble && (p.Position - point).Length <= (p.BubbleRadius + 8) * DisplayScale);
            if (idx < 0) return false;

            var popped = Particles[idx];
            Particles.RemoveAt(idx);
            Particles.Add(new Particle
            {
                Kind = ParticleKind.PopBurst,
                Position = popped.Position,
                Velocity = new Vector(0, 0),
                Lifetime = 0.28
            });
            SoundManager.Shared.Play(AxoSoundEffect.BubblePop);
            _idleSinceInteraction = 0;
            TotalBubblesPopped += 1;
            CurrentBubbleCombo += 1;
            _bubbleComboResetTimer = 3.2;
            if (CurrentBubbleCombo > BestBubbleCombo)
            {
                BestBubbleCombo = CurrentBubbleCombo;
            }
            if (CurrentBubbleCombo >= 3)
            {
                SpeechBanner = new PetSpeechBanner { Text = $"🫧 Combo x{CurrentBubbleCombo} !", RemainingTime = 1.8 };
                if (CurrentBubbleCombo % 5 == 0) SpawnHeartBurst(2);
            }
            OnStatsChanged?.Invoke();
            return true;
        }

        public void BeginDrag(Point point)
        {
            _idleSinceInteraction = 0;
            _isDraggingEgg = State == PetState.Egg;
            State = PetState.Dragged;
            _dragOffset = Position - point;
            _lastDragPosition = Position;
            _dragVelocity = new Vector(0, 0);
            _smoothDragVx = 0;
            _dragBubbleCooldown = 0.6;
            _turnTimer = 0;
            _swimTransitionTimer = 0;
        }

        public void UpdateDrag(Point point, double dt = 1.0 / 60.0)
        {
            if (State != PetState.Dragged) return;
            var nextPos = point + _dragOffset;
            double safeDt = Math.Max(dt, 0.012);
            double maxV = 700 * DisplayScale;
            double rawVx = Math.Clamp((nextPos.X - _lastDragPosition.X) / safeDt, -maxV, maxV);
            double rawVy = Math.Clamp((nextPos.Y - _lastDragPosition.Y) / safeDt, -maxV, maxV);

            _smoothDragVx += (rawVx - _smoothDragVx) * 0.25;
            _dragVelocity = new Vector(_smoothDragVx * 0.32, rawVy * 0.25);

            Position = nextPos;
            _lastDragPosition = nextPos;
        }

        public void EndDrag()
        {
            if (State != PetState.Dragged) return;
            if (_isDraggingEgg)
            {
                _isDraggingEgg = false;
                Velocity = new Vector(0, 0);
                RotationAngle = 0;
                State = PetState.Egg;
                UpdateCurrentScreenIndex();
                return;
            }
            Velocity = _dragVelocity;
            _bounceImpulse = 0.14;
            State = PetState.Swimming;
            _stateTimer = 0;
            RotationAngle = 0;
            UpdateCurrentScreenIndex();
            PickNewSwimTarget();
        }

        public void TriggerHappySpin()
        {
            if (State == PetState.Egg || State == PetState.AscendingToLagoon) return;
            _idleSinceInteraction = 0;
            State = PetState.HappySpin;
            _spinProgress = 0;
            _bounceImpulse = 0.15;
            SpawnHeartBurst(3);
            SpawnBubbleBurst(5);
        }

        public void ToggleSleep()
        {
            if (State == PetState.Egg || State == PetState.AscendingToLagoon) return;
            if (State == PetState.Sleeping) WakeUp();
            else StartNap();
        }

        private void StartNap()
        {
            State = PetState.Sleeping;
            _stateTimer = 0;
            _eatAnimTimer = 0;
            _sleepBubblePopTimer = 0;
            _sleepHoverArmed = false;
            _napMaxDuration = RandRange(65, 120);
            Velocity = new Vector(0, 0);
            SpawnSleepZ();
        }

        public void TriggerSleepBubblePop()
        {
            if (State != PetState.Sleeping || _sleepBubblePopTimer > 0) return;
            _sleepBubblePopTimer = 0.36;
            _sleepHoverArmed = false;
            _bounceImpulse = 0.15;
            SoundManager.Shared.Play(AxoSoundEffect.SleepBubblePop);
            foreach (double dx in new[] { -1.0, 1.0 })
            {
                Particles.Add(new Particle
                {
                    Kind = ParticleKind.PopBurst,
                    Position = new Point(
                        Position.X + dx * PetFrameSize.Width * 0.36,
                        Position.Y + RandRange(-12, 8) * DisplayScale
                    ),
                    Velocity = new Vector(0, 0),
                    Lifetime = 0.28
                });
            }
            OnStatsChanged?.Invoke();
        }

        public void WakeUp()
        {
            _idleSinceInteraction = 0;
            _sleepBubblePopTimer = 0;
            _sleepHoverArmed = false;
            State = PetState.Swimming;
            _stateTimer = 0;
            _bounceImpulse = 0.12;
            PickNewSwimTarget();
            SpawnBubble(MouthPosition());
        }

        public bool DropFood()
        {
            if (State == PetState.Egg || State == PetState.AscendingToLagoon)
            {
                SpeechBanner = new PetSpeechBanner { Text = "🥚 L'œuf n'a pas encore faim !", RemainingTime = 2.2 };
                OnStatsChanged?.Invoke();
                return false;
            }
            if (Shells < AxoEconomy.FoodCost)
            {
                SpeechBanner = new PetSpeechBanner { Text = $"🐚 Pas assez ({AxoEconomy.FoodCost} 🐚 requis)", RemainingTime = 2.5 };
                OnStatsChanged?.Invoke();
                return false;
            }

            Shells -= AxoEconomy.FoodCost;
            _idleSinceInteraction = 0;
            if (State == PetState.Sleeping) WakeUp();
            else if (State.Kind == PetStateKind.ActivityReaction) State = PetState.Swimming;

            double margin = 90 * DisplayScale;
            double minX = Bounds.Left + margin;
            double maxX = Math.Max(minX + 20, Bounds.Right - margin);
            double dropX = RandRange(minX, maxX);
            double dropY = Bounds.Top + 40 * DisplayScale;
            Foods.Add(new FoodItem
            {
                Position = new Point(dropX, dropY),
                Velocity = new Vector(RandRange(-14, 14) * DisplayScale, 42 * DisplayScale) // Falls down (+Y)
            });
            OnStatsChanged?.Invoke();
            return true;
        }

        public void SpawnBubbleBurst(int count = 5)
        {
            _idleSinceInteraction = 0;
            for (int i = 0; i < count; i++)
            {
                var m = MouthPosition();
                SpawnBubble(new Point(
                    m.X + RandRange(-22, 22) * DisplayScale,
                    m.Y + RandRange(-16, 12) * DisplayScale
                ));
            }
        }

        public void SpawnBubbleRain()
        {
            _idleSinceInteraction = 0;
            if (State == PetState.Sleeping) WakeUp();
            for (int i = 0; i < 10; i++)
            {
                double x = Math.Clamp(Position.X + RandRange(-180, 180) * DisplayScale, Bounds.Left + 40, Bounds.Right - 40);
                double y = Math.Clamp(Position.Y + RandRange(-60, 90) * DisplayScale, Bounds.Top + 120, Bounds.Bottom - 40);
                SpawnBubble(new Point(x, y));
            }
        }

        public void LaunchToyPearl()
        {
            if (State == PetState.Egg || State == PetState.AscendingToLagoon) return;
            _idleSinceInteraction = 0;
            if (State == PetState.Sleeping) WakeUp();
            double startX = Bounds.Left + Bounds.Width * 0.5 + RandRange(-180, 180) * DisplayScale;
            double startY = Bounds.Top + 70 * DisplayScale;
            double dir = Random.Shared.Next(2) == 0 ? 1.0 : -1.0;
            ToyPearl = new ToyPearl
            {
                Position = new Point(startX, startY),
                Velocity = new Vector(dir * RandRange(170, 250) * DisplayScale, 110 * DisplayScale)
            };
            State = PetState.ChasingToy;
        }

        public void TriggerHydrationReminder()
        {
            _idleSinceInteraction = 0;
            if (State == PetState.Sleeping) WakeUp();
            SpeechBanner = new PetSpeechBanner
            {
                Text = "💧 Pense à boire de l'eau !",
                IsHydrationReminder = true,
                RemainingTime = 14.0
            };
            SpawnBubbleBurst(4);
        }

        public void TriggerPomodoroCelebration(string message)
        {
            _idleSinceInteraction = 0;
            if (State == PetState.Sleeping) WakeUp();
            SpeechBanner = new PetSpeechBanner { Text = message, RemainingTime = 6.0 };
            TriggerHappySpin();
            SpawnBubbleRain();
        }

        // MARK: - V5 Economy & Cosmetics Actions

        public void EarnShells(int amount)
        {
            if (amount <= 0) return;
            Shells += amount;
            OnStatsChanged?.Invoke();
        }

        public void LabAddShells(int amount)
        {
            if (amount <= 0) return;
            Shells += amount;
            SoundManager.Shared.Play(AxoSoundEffect.Buy);
            SpeechBanner = new PetSpeechBanner { Text = $"🧪 +{amount} 🐚 ajoutés !", RemainingTime = 2.4 };
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        private int UnlockMorphWithBestiaryReward(AxoMorph targetMorph)
        {
            var prefs = PetPreferences.Shared;
            bool newlyUnlocked = prefs.UnlockMorph(targetMorph);
            if (!newlyUnlocked) return 0;

            int bonus = AxoEconomy.BestiaryDiscoveryReward(targetMorph.Rarity());
            if (prefs.DiscoveredMorphs.Count == AxoMorphExtensions.All.Length && !prefs.BestiaryCompletionClaimed)
            {
                prefs.BestiaryCompletionClaimed = true;
                bonus += AxoEconomy.BestiaryCompletionBonus;
            }
            EarnShells(bonus);
            return bonus;
        }

        public bool BuyCosmetic(AxoCosmetic cosmetic)
        {
            if (OwnedCosmetics.Contains(cosmetic) || Shells < cosmetic.Price()) return false;
            Shells -= cosmetic.Price();
            OwnedCosmetics.Add(cosmetic);
            EquippedCosmetics[cosmetic.Slot()] = cosmetic;
            SoundManager.Shared.Play(AxoSoundEffect.Buy);
            if (cosmetic.Rarity() == MorphRarity.Legendary)
            {
                SoundManager.Shared.Play(AxoSoundEffect.Legendary);
                SpawnMorphSparkle(12);
            }
            else if (cosmetic.Rarity() == MorphRarity.Rare)
            {
                SpawnMorphSparkle(5);
            }
            SpawnHeartBurst(2);
            SpeechBanner = new PetSpeechBanner { Text = $"🛍️ {cosmetic.DisplayName()} !", RemainingTime = 3.0 };
            SaveStateNow();
            OnStatsChanged?.Invoke();
            return true;
        }

        public void ToggleEquipCosmetic(AxoCosmetic cosmetic)
        {
            if (!OwnedCosmetics.Contains(cosmetic)) return;
            var slot = cosmetic.Slot();
            if (EquippedCosmetics.TryGetValue(slot, out var current) && current == cosmetic)
            {
                EquippedCosmetics.Remove(slot);
            }
            else
            {
                EquippedCosmetics[slot] = cosmetic;
                if (cosmetic.Rarity() == MorphRarity.Legendary) SpawnMorphSparkle(6);
            }
            SoundManager.Shared.Play(AxoSoundEffect.Equip);
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public void UnequipAllCosmetics()
        {
            if (EquippedCosmetics.Count == 0) return;
            EquippedCosmetics.Clear();
            SoundManager.Shared.Play(AxoSoundEffect.Equip);
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        // MARK: - V6 Contextual PC Activity & Naming

        public void UpdateForegroundApp(string? processName, string? windowTitle)
        {
            var detected = AppActivityExtensions.Classify(processName, windowTitle);
            if (detected != DetectedAppActivity)
            {
                DetectedAppActivity = detected;
                if (detected != null && _nextActivityReactionTimer > 55.0)
                {
                    _nextActivityReactionTimer = RandRange(35, 65);
                }
            }
        }

        private void MaybeTriggerContextualActivity(double dt)
        {
            if (!IsActivityReactionsEnabled || IsMinimalistMode || IsFocusModeActive ||
                IsBreakModeActive || IsFollowCursor || Foods.Count > 0 || ToyPearl != null ||
                _isCrossingScreens || DetectedAppActivity is not AppActivityKind kind)
            {
                return;
            }
            _nextActivityReactionTimer -= dt;
            if (_nextActivityReactionTimer <= 0)
            {
                _nextActivityReactionTimer = RandRange(120, 210);
                TriggerActivityReaction(kind, RandRange(13, 19), showSpeech: true);
            }
        }

        public void TriggerActivityReaction(AppActivityKind kind, double duration = 16.0, bool showSpeech = true)
        {
            if (State == PetState.Egg || State == PetState.AscendingToLagoon) return;
            _idleSinceInteraction = 0;
            IsFocusModeActive = false;
            IsBreakModeActive = false;
            State = PetState.ActivityReaction(kind);
            _stateTimer = 0;
            _activityReactionDuration = duration;
            Velocity = new Vector(0, 0);
            _turnTimer = 0;
            _swimTransitionTimer = 0;
            _nextPageTurnTimer = 3.2;
            _pageTurnAnimTimer = 0;
            _bounceImpulse = 0.10;
            if (showSpeech)
            {
                SpeechBanner = new PetSpeechBanner { Text = kind.SpeechText(), RemainingTime = 3.0 };
            }
            OnStatsChanged?.Invoke();
        }

        public void RenamePet(string rawName)
        {
            string trimmed = (rawName ?? string.Empty).Trim();
            if (trimmed.Length > 18) trimmed = trimmed[..18];
            PetName = string.IsNullOrWhiteSpace(trimmed) ? "AxoPet" : trimmed;
            SpeechBanner = new PetSpeechBanner { Text = $"💖 Je m'appelle {PetName} !", RemainingTime = 2.8 };
            SpawnHeartBurst(3);
            SoundManager.Shared.Play(AxoSoundEffect.Pet);
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public void EquipMorph(AxoMorph newMorph)
        {
            int bestiaryBonus = UnlockMorphWithBestiaryReward(newMorph);
            Morph = newMorph;
            if (newMorph.Rarity() == MorphRarity.Legendary)
            {
                SpawnMorphSparkle(8);
                SoundManager.Shared.Play(AxoSoundEffect.Legendary);
            }
            else if (newMorph.Rarity() == MorphRarity.Rare)
            {
                SpawnMorphSparkle(4);
                SoundManager.Shared.Play(AxoSoundEffect.Rare);
            }
            if (bestiaryBonus > 0)
            {
                SpeechBanner = new PetSpeechBanner { Text = $"📖 Nouveau ! +{bestiaryBonus} 🐚", RemainingTime = 3.2 };
            }
            SpawnBubbleBurst(3);
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public void TestRollMorph(MorphRarity? forcedRarity = null)
        {
            var rolled = forcedRarity.HasValue ? AxoMorphExtensions.RandomByRarity(forcedRarity.Value) : AxoMorphExtensions.RandomForNewEgg();
            bool wasNew = !PetPreferences.Shared.DiscoveredMorphs.Contains(rolled);
            EquipMorph(rolled);
            string prefix = rolled.Rarity() == MorphRarity.Legendary ? "🌟 LÉGENDAIRE ! " : (rolled.Rarity() == MorphRarity.Rare ? "💎 RARE ! " : "✨ ");
            string extra = wasNew ? $" (+{AxoEconomy.BestiaryDiscoveryReward(rolled.Rarity())} 🐚)" : string.Empty;
            SpeechBanner = new PetSpeechBanner { Text = $"{prefix}{rolled.DisplayName()}{extra}", RemainingTime = 3.5 };
        }

        // MARK: - Life Cycle & Labo Helpers

        public void HatchEggNow()
        {
            _isDraggingEgg = false;
            _eggHatchingTimer = 0;
            LifeStage = AxoLifeStage.Baby;
            StageAgeSeconds = 0;
            StageThresholdSeconds = AxoLifeStage.Baby.RollRandomDurationSeconds();
            int bonus = UnlockMorphWithBestiaryReward(Morph);
            string bonusTag = bonus > 0 ? $" +{bonus}🐚" : string.Empty;
            State = PetState.HappySpin;
            _spinProgress = 0;
            SpawnHeartBurst(4);
            SpawnBubbleBurst(8);
            if (Morph.Rarity() == MorphRarity.Legendary)
            {
                SpawnMorphSparkle(12);
                SoundManager.Shared.Play(AxoSoundEffect.Legendary);
                SpeechBanner = new PetSpeechBanner { Text = $"🌟 LÉGENDAIRE ! {Morph.DisplayName()}{bonusTag}", RemainingTime = 5.5 };
            }
            else if (Morph.Rarity() == MorphRarity.Rare)
            {
                SpawnMorphSparkle(6);
                SoundManager.Shared.Play(AxoSoundEffect.Rare);
                SpeechBanner = new PetSpeechBanner { Text = $"💎 RARE ! {Morph.DisplayName()}{bonusTag}", RemainingTime = 4.8 };
            }
            else
            {
                SoundManager.Shared.Play(AxoSoundEffect.Grow);
                SpeechBanner = new PetSpeechBanner { Text = $"🐣 {Morph.DisplayName()} ({Personality.DisplayName()}){bonusTag}", RemainingTime = 4.5 };
            }
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        private void AdvanceLifeStage()
        {
            StageAgeSeconds = 0;
            switch (LifeStage)
            {
                case AxoLifeStage.Egg:
                    HatchEggNow();
                    return;
                case AxoLifeStage.Baby:
                    LifeStage = AxoLifeStage.Junior;
                    StageThresholdSeconds = AxoLifeStage.Junior.RollRandomDurationSeconds();
                    SoundManager.Shared.Play(AxoSoundEffect.Grow);
                    SpawnHeartBurst(3);
                    SpeechBanner = new PetSpeechBanner { Text = "🌱 J'ai grandi !", RemainingTime = 3.5 };
                    break;
                case AxoLifeStage.Junior:
                    LifeStage = AxoLifeStage.Adult;
                    StageThresholdSeconds = AxoLifeStage.Adult.RollRandomDurationSeconds();
                    SoundManager.Shared.Play(AxoSoundEffect.Grow);
                    SpawnHeartBurst(3);
                    SpeechBanner = new PetSpeechBanner { Text = "🌸 Me voilà adulte !", RemainingTime = 3.5 };
                    break;
                case AxoLifeStage.Adult:
                    LifeStage = AxoLifeStage.Elder;
                    StageThresholdSeconds = AxoLifeStage.Elder.RollRandomDurationSeconds();
                    SoundManager.Shared.Play(AxoSoundEffect.Rare);
                    SpawnHeartBurst(4);
                    SpeechBanner = new PetSpeechBanner { Text = "✨ Axolotl Sage !", RemainingTime = 4.0 };
                    break;
                case AxoLifeStage.Elder:
                    TriggerStarryLagoonRetirement();
                    return;
            }
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public void TriggerStarryLagoonRetirement()
        {
            IsFocusModeActive = false;
            IsBreakModeActive = false;
            State = PetState.AscendingToLagoon;
            _lagoonAscendTimer = 3.4;
            Velocity = new Vector(0, 0);
            SoundManager.Shared.Play(AxoSoundEffect.Lagoon);
            SpawnHeartBurst(5);
            SpawnBubbleBurst(8);
            SpeechBanner = new PetSpeechBanner { Text = "✨ Vers le Lagon Étoilé ! Nouvel œuf 🥚", RemainingTime = 4.5 };
            OnStatsChanged?.Invoke();
        }

        private void CompleteLagoonTransitionToNewEgg()
        {
            Generation += 1;
            Personality = AxoPersonalityExtensions.Random();
            Morph = AxoMorphExtensions.RandomForNewEgg();
            Hunger = 95;
            Happiness = 95;
            LifeStage = AxoLifeStage.Egg;
            StageAgeSeconds = 0;
            StageThresholdSeconds = AxoLifeStage.Egg.RollRandomDurationSeconds();
            _eggHatchingTimer = 0;
            Position = new Point(Bounds.Left + Bounds.Width * 0.5, Bounds.Top + Bounds.Height * 0.5);
            State = PetState.Egg;
            SpawnBubbleBurst(6);
            SpeechBanner = new PetSpeechBanner { Text = $"🥚 Nouvel œuf (Gén. {Generation}) !", RemainingTime = 4.0 };
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public bool TriggerPlayfulScreenHop()
        {
            if (_screenBounds.Count <= 1) return false;
            int targetIdx;
            if (CurrentScreenIndex == 0)
            {
                var secondary = Enumerable.Range(1, _screenBounds.Count - 1).ToArray();
                targetIdx = secondary[Random.Shared.Next(secondary.Length)];
            }
            else
            {
                targetIdx = 0;
            }
            return SwimToScreen(targetIdx);
        }

        public bool ReturnToPrimaryScreen()
        {
            if (_screenBounds.Count <= 1 || CurrentScreenIndex == 0) return false;
            return SwimToScreen(0);
        }

        private bool SwimToScreen(int targetIdx)
        {
            if (targetIdx < 0 || targetIdx >= _screenBounds.Count) return false;
            var targetScreen = _screenBounds[targetIdx];
            double padX = Math.Max(90 * DisplayScale, PetFrameSize.Width * 0.8);
            double padY = Math.Max(80 * DisplayScale, PetFrameSize.Height * 0.9);
            double minX = targetScreen.Left + padX;
            double maxX = Math.Max(minX + 10, targetScreen.Right - padX);
            double minY = targetScreen.Top + padY;
            double maxY = Math.Max(minY + 10, targetScreen.Bottom - padY);

            if (IsEdgeOnlyMode)
            {
                bool useBottom = Random.Shared.Next(2) == 0;
                _currentEdgeIndex = useBottom ? 0 : 2;
                double edgeY = useBottom ? (targetScreen.Bottom - padY) : (targetScreen.Top + padY);
                _swimTarget = new Point(RandRange(minX, maxX), edgeY);
            }
            else
            {
                _swimTarget = new Point(RandRange(minX, maxX), RandRange(minY, maxY));
            }
            _isCrossingScreens = true;
            State = PetState.Swimming;
            _stateTimer = 0;
            _idleSinceInteraction = 0;
            SpawnBubbleBurst(3);
            return true;
        }

        public void TestTriggerTurn()
        {
            _previewDraggedTimer = 0;
            if (State == PetState.Sleeping || State == PetState.FocusReading || State == PetState.BreakRelax)
                State = PetState.Swimming;
            StartTurn(!FacingRight);
        }

        public void TestTriggerTransition()
        {
            _previewDraggedTimer = 0;
            _transitioningToSwim = !_transitioningToSwim;
            _swimTransitionTimer = 0.45;
            State = _transitioningToSwim ? PetState.Swimming : PetState.Floating;
        }

        public void TestTriggerPetted()
        {
            _previewDraggedTimer = 0;
            State = PetState.Petted;
            _pettedHoldTimer = 2.2;
            SpawnHeartBurst(3);
        }

        public void TestTriggerEat()
        {
            _previewDraggedTimer = 0;
            _eatAnimTimer = 0.9;
            SpawnHeartBurst(2);
            SpawnBubble(MouthPosition());
        }

        public void TestTriggerDraggedPreview()
        {
            State = PetState.Dragged;
            _previewDraggedTimer = 3.0;
            _smoothDragVx = 0;
            _turnTimer = 0;
            _swimTransitionTimer = 0;
        }

        public void TestSetMood(AxoMood mood)
        {
            IsCareSystemEnabled = true;
            if (State == PetState.Egg || State == PetState.AscendingToLagoon)
            {
                LifeStage = AxoLifeStage.Adult;
                State = PetState.Floating;
            }
            switch (mood)
            {
                case AxoMood.Ecstatic:
                    Hunger = 95; Happiness = 95;
                    SpawnHeartBurst(3);
                    SpeechBanner = new PetSpeechBanner { Text = "✨ Rayonnant !", RemainingTime = 2.2 };
                    break;
                case AxoMood.Happy:
                    Hunger = 75; Happiness = 70;
                    break;
                case AxoMood.Hungry:
                    Hunger = 20; Happiness = 75;
                    State = PetState.Floating;
                    _lastAlertedMood = AxoMood.Hungry;
                    SoundManager.Shared.Play(AxoSoundEffect.Hungry);
                    SpeechBanner = new PetSpeechBanner { Text = "🦐 Petit creux…", RemainingTime = 2.5 };
                    break;
                case AxoMood.Sulky:
                    Hunger = 80; Happiness = 20;
                    State = PetState.Floating;
                    _lastAlertedMood = AxoMood.Sulky;
                    SoundManager.Shared.Play(AxoSoundEffect.Sulky);
                    SpeechBanner = new PetSpeechBanner { Text = "🥺 Un petit câlin ?", RemainingTime = 2.5 };
                    break;
            }
            OnStatsChanged?.Invoke();
        }

        public void TestSetLifeStage(AxoLifeStage stage)
        {
            IsAgingEnabled = true;
            LifeStage = stage;
            StageAgeSeconds = 0;
            StageThresholdSeconds = stage.RollRandomDurationSeconds();
            _eggHatchingTimer = 0;
            if (stage == AxoLifeStage.Egg) State = PetState.Egg;
            else
            {
                State = PetState.Swimming;
                PickNewSwimTarget();
            }
            SaveStateNow();
            OnStatsChanged?.Invoke();
        }

        public void TestTriggerHatch()
        {
            IsAgingEnabled = true;
            LifeStage = AxoLifeStage.Egg;
            State = PetState.Egg;
            _eggHatchingTimer = 1.4;
            SoundManager.Shared.Play(AxoSoundEffect.EggCrack);
        }

        public void TestTriggerPageTurn() => _pageTurnAnimTimer = 0.85;

        public void TestTriggerWave()
        {
            _previewDraggedTimer = 0;
            _borderCrossAnimTimer = BorderCrossAnimDuration;
            SoundManager.Shared.Play(AxoSoundEffect.Wave);
            SpawnHeartBurst(2);
            SpawnBubbleBurst(3);
            SpeechBanner = new PetSpeechBanner { Text = "Coucou ! 👋", RemainingTime = 2.0 };
        }

        public void TestResetNormal()
        {
            _previewDraggedTimer = 0;
            _isCrossingScreens = false;
            _borderCrossAnimTimer = 0;
            IsFocusModeActive = false;
            IsBreakModeActive = false;
            ToyPearl = null;
            Foods.Clear();
            State = PetState.Swimming;
            _stateTimer = 0;
            PickNewSwimTarget();
        }

        // MARK: - Internal Helpers

        private Point FocusCornerPosition => new(
            Bounds.Right - PetFrameSize.Width * 0.62,
            Bounds.Bottom - PetFrameSize.Height * 0.52
        );

        private void StartTurn(bool toRight)
        {
            FacingRight = toRight;
            _turningToRight = toRight;
            _turnTimer = TurnDuration;
        }

        private void SteerToward(Point target, double maxSpeed, double responsiveness, double dt)
        {
            double dx = target.X - Position.X;
            double dy = target.Y - Position.Y;
            double dist = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy));
            double slowRadius = 95 * DisplayScale;
            double desiredSpeed = dist < slowRadius ? maxSpeed * (dist / slowRadius) : maxSpeed;
            double desiredVx = (dx / dist) * desiredSpeed;
            double desiredVy = (dy / dist) * desiredSpeed;

            double blend = Math.Min(1.0, dt * responsiveness);
            Velocity = new Vector(
                Velocity.X + (desiredVx - Velocity.X) * blend,
                Velocity.Y + (desiredVy - Velocity.Y) * blend
            );

            double bob = Math.Sin(ElapsedTime * 2.2) * 8.5 * DisplayScale;
            double strokePulse = 1.0 + 0.06 * Math.Sin(_swimAnimPhase * (Math.PI / 2.0));
            Position = new Point(
                Position.X + Velocity.X * strokePulse * dt,
                Position.Y + (Velocity.Y * strokePulse + bob) * dt
            );

            double vxThreshold = 10 * DisplayScale;
            if (Velocity.X > vxThreshold && !FacingRight) StartTurn(true);
            else if (Velocity.X < -vxThreshold && FacingRight) StartTurn(false);

            double rawTilt = Math.Atan2(Velocity.Y, Math.Max(45 * DisplayScale, Math.Abs(Velocity.X))) * 0.24;
            double clampedTilt = Math.Clamp(rawTilt, -0.20, 0.20);
            // Windows Y-down + WPF clockwise RotateTransform: +angle tilts right-facing nose down
            double signedTilt = FacingRight ? clampedTilt : -clampedTilt;
            RotationAngle += (signedTilt - RotationAngle) * Math.Min(1.0, dt * 6.0);
        }

        private void PickNewSwimTarget()
        {
            double padX = Math.Max(80 * DisplayScale, PetFrameSize.Width * 0.7);
            double padY = Math.Max(70 * DisplayScale, PetFrameSize.Height * 0.9);
            double minX = Bounds.Left + padX;
            double maxX = Math.Max(minX + 10, Bounds.Right - padX);
            double minY = Bounds.Top + padY;
            double maxY = Math.Max(minY + 10, Bounds.Bottom - padY);

            if (IsEdgeOnlyMode)
            {
                double cornerDist = 140 * DisplayScale;
                bool nearBottomLeft = Position.X < minX + cornerDist && Position.Y > maxY - cornerDist;
                bool nearBottomRight = Position.X > maxX - cornerDist && Position.Y > maxY - cornerDist;
                bool nearTopRight = Position.X > maxX - cornerDist && Position.Y < minY + cornerDist;
                bool nearTopLeft = Position.X < minX + cornerDist && Position.Y < minY + cornerDist;

                if (_currentEdgeIndex == 0) // Bottom
                {
                    if (nearBottomRight) _currentEdgeIndex = Random.Shared.Next(2) == 0 ? 1 : 0;
                    else if (nearBottomLeft) _currentEdgeIndex = Random.Shared.Next(2) == 0 ? 3 : 0;
                }
                else if (_currentEdgeIndex == 1) // Right
                {
                    if (nearTopRight) _currentEdgeIndex = Random.Shared.Next(2) == 0 ? 2 : 1;
                    else if (nearBottomRight) _currentEdgeIndex = Random.Shared.Next(2) == 0 ? 0 : 1;
                }
                else if (_currentEdgeIndex == 2) // Top
                {
                    if (nearTopLeft) _currentEdgeIndex = Random.Shared.Next(2) == 0 ? 3 : 2;
                    else if (nearTopRight) _currentEdgeIndex = Random.Shared.Next(2) == 0 ? 1 : 2;
                }
                else // Left
                {
                    if (nearBottomLeft) _currentEdgeIndex = Random.Shared.Next(2) == 0 ? 0 : 3;
                    else if (nearTopLeft) _currentEdgeIndex = Random.Shared.Next(2) == 0 ? 2 : 3;
                }

                double inset = 16 * DisplayScale;
                _swimTarget = _currentEdgeIndex switch
                {
                    0 => new Point(Random.Shared.Next(2) == 0 ? (Random.Shared.Next(2) == 0 ? minX : maxX) : RandRange(minX, maxX), maxY - RandRange(0, inset)),
                    1 => new Point(maxX - RandRange(0, inset), Random.Shared.Next(2) == 0 ? (Random.Shared.Next(2) == 0 ? minY : maxY) : RandRange(minY, maxY)),
                    2 => new Point(Random.Shared.Next(2) == 0 ? (Random.Shared.Next(2) == 0 ? minX : maxX) : RandRange(minX, maxX), minY + RandRange(0, inset)),
                    _ => new Point(minX + RandRange(0, inset), Random.Shared.Next(2) == 0 ? (Random.Shared.Next(2) == 0 ? minY : maxY) : RandRange(minY, maxY))
                };
                return;
            }

            for (int i = 0; i < 5; i++)
            {
                var candidate = new Point(RandRange(minX, maxX), RandRange(minY, maxY));
                if ((candidate - Position).Length > 170 * DisplayScale)
                {
                    _swimTarget = candidate;
                    return;
                }
            }
            _swimTarget = new Point(RandRange(minX, maxX), RandRange(minY, maxY));
        }

        private void UpdateCurrentScreenIndex()
        {
            for (int idx = 0; idx < _screenBounds.Count; idx++)
            {
                var rect = _screenBounds[idx];
                var padded = rect;
                padded.Inflate(4, 4);
                if (padded.Contains(Position))
                {
                    if (CurrentScreenIndex != idx)
                    {
                        CurrentScreenIndex = idx;
                        Bounds = rect;
                        _secondaryScreenStayTimer = 0;
                        if (State != PetState.Dragged && !IsMinimalistMode)
                        {
                            _borderCrossAnimTimer = BorderCrossAnimDuration;
                            _bounceImpulse = 0.16;
                            SoundManager.Shared.Play(AxoSoundEffect.Wave);
                            SpawnBubbleBurst(6);
                            SpawnHeartBurst(3);
                            SpeechBanner = new PetSpeechBanner
                            {
                                Text = idx == 0 ? "De retour ! ✨" : "Coucou ! 👋",
                                RemainingTime = 2.3
                            };
                        }
                    }
                    return;
                }
            }
        }

        private void UpdateCareAndAging(double dt, Point mousePx)
        {
            _passiveShellTimer += dt;
            if (_passiveShellTimer >= AxoEconomy.PassiveIntervalSeconds)
            {
                _passiveShellTimer -= AxoEconomy.PassiveIntervalSeconds;
                EarnShells(AxoEconomy.PassiveReward);
            }

            if (IsCareSystemEnabled && State != PetState.Egg && !_isDraggingEgg && State != PetState.AscendingToLagoon)
            {
                double hungerRate = Personality == AxoPersonality.Foodie ? 0.042 : 0.030;
                double happyRate = Personality == AxoPersonality.Cuddly ? 0.028 : 0.020;
                Hunger = Math.Max(10, Hunger - hungerRate * dt);
                Happiness = Math.Max(12, Happiness - happyRate * dt);

                _carePersistAccumulator += dt;
                double persistInterval = IsPowerSaverMode ? 30.0 : 10.0;
                if (_carePersistAccumulator >= persistInterval)
                {
                    _carePersistAccumulator = 0;
                    var prefs = PetPreferences.Shared;
                    prefs.Hunger = Hunger;
                    prefs.Happiness = Happiness;
                    prefs.StageAgeSeconds = StageAgeSeconds;
                    prefs.Save();
                    OnStatsChanged?.Invoke();
                }

                _personalityQuirkTimer -= dt;
                if (_personalityQuirkTimer <= 0 && !IsFocusModeActive && !IsBreakModeActive && State == PetState.Swimming)
                {
                    _personalityQuirkTimer = RandRange(26, 48);
                    switch (Personality)
                    {
                        case AxoPersonality.Playful:
                            TriggerHappySpin();
                            SpeechBanner ??= new PetSpeechBanner { Text = "🫧 On joue ?", RemainingTime = 2.4 };
                            break;
                        case AxoPersonality.Curious:
                            if (Bounds.Contains(mousePx))
                            {
                                _swimTarget = new Point(
                                    mousePx.X + RandRange(-60, 60) * DisplayScale,
                                    mousePx.Y + RandRange(-50, 50) * DisplayScale
                                );
                            }
                            SpeechBanner ??= new PetSpeechBanner { Text = "👀 Qu'est-ce que tu fais ?", RemainingTime = 2.6 };
                            break;
                        case AxoPersonality.Dreamy:
                            EnterFloatingState();
                            SpeechBanner ??= new PetSpeechBanner { Text = "☁️ Tellement paisible…", RemainingTime = 2.6 };
                            break;
                        case AxoPersonality.Foodie:
                            SpeechBanner ??= new PetSpeechBanner { Text = "🦐 Une crevette ?", RemainingTime = 2.5 };
                            break;
                        case AxoPersonality.Cuddly:
                            SpawnHeartBurst(2);
                            SpeechBanner ??= new PetSpeechBanner { Text = "💖 J'aime être avec toi", RemainingTime = 2.6 };
                            break;
                    }
                }

                var moodNow = CurrentMood;
                if (moodNow != _lastAlertedMood)
                {
                    if (moodNow == AxoMood.Hungry) SoundManager.Shared.Play(AxoSoundEffect.Hungry);
                    else if (moodNow == AxoMood.Sulky) SoundManager.Shared.Play(AxoSoundEffect.Sulky);
                    _lastAlertedMood = moodNow;
                }

                _moodHintCooldown -= dt;
                if (_moodHintCooldown <= 0 && SpeechBanner == null && !IsFocusModeActive && State != PetState.Sleeping)
                {
                    if (moodNow == AxoMood.Hungry)
                    {
                        SpeechBanner = new PetSpeechBanner { Text = "🦐 Petit creux…", RemainingTime = 3.5 };
                        SoundManager.Shared.Play(AxoSoundEffect.Hungry);
                        _moodHintCooldown = 65.0;
                    }
                    else if (moodNow == AxoMood.Sulky)
                    {
                        SpeechBanner = new PetSpeechBanner { Text = "🥺 Un petit câlin ?", RemainingTime = 3.5 };
                        SoundManager.Shared.Play(AxoSoundEffect.Sulky);
                        _moodHintCooldown = 65.0;
                    }
                }
            }

            if (IsAgingEnabled && State != PetState.AscendingToLagoon)
            {
                StageAgeSeconds += dt;
                if (LifeStage == AxoLifeStage.Egg)
                {
                    if (State != PetState.Egg && !_isDraggingEgg) State = PetState.Egg;
                    double remaining = StageThresholdSeconds - StageAgeSeconds;
                    if (remaining <= 2.2 && _eggHatchingTimer <= 0 && !_isDraggingEgg)
                    {
                        _eggHatchingTimer = 2.2;
                        SoundManager.Shared.Play(AxoSoundEffect.EggCrack);
                    }
                    if (StageAgeSeconds >= StageThresholdSeconds && !_isDraggingEgg)
                    {
                        HatchEggNow();
                    }
                }
                else if (StageAgeSeconds >= StageThresholdSeconds)
                {
                    AdvanceLifeStage();
                }
            }
        }

        private void UpdateSpecialLifeStates(double dt)
        {
            if (State == PetState.Egg)
            {
                Velocity = new Vector(0, 0);
                Position = new Point(Position.X, Position.Y + Math.Sin(ElapsedTime * 2.4) * 9 * DisplayScale * dt);
                RotationAngle = Math.Sin(ElapsedTime * 3.0) * 0.07;
                if (_eggHatchingTimer > 0)
                {
                    _eggHatchingTimer = Math.Max(0, _eggHatchingTimer - dt);
                    RotationAngle = Math.Sin(ElapsedTime * 18.0) * 0.14;
                    if (_eggHatchingTimer == 0) HatchEggNow();
                }
            }
            else if (State == PetState.AscendingToLagoon)
            {
                _lagoonAscendTimer -= dt;
                // Ascend upward (negative Y in Windows!)
                Position = new Point(Position.X, Position.Y - 28 * DisplayScale * dt);
                RotationAngle = Math.Sin(ElapsedTime * 3.0) * 0.05;
                if (((int)(ElapsedTime * 10) % 4) == 0 && Random.Shared.Next(3) == 0)
                {
                    SpawnBubble(new Point(Position.X + RandRange(-18, 18) * DisplayScale, Position.Y + 10 * DisplayScale));
                }
                if (_lagoonAscendTimer <= 0)
                {
                    CompleteLagoonTransitionToNewEgg();
                }
            }
        }

        private void UpdateMorphAura(double dt)
        {
            if (IsMinimalistMode || IsPowerSaverMode || State == PetState.Sleeping) return;
            if (Morph.Rarity() == MorphRarity.Legendary || HasLegendaryCosmeticEquipped)
            {
                _auraSparkleTimer -= dt;
                if (_auraSparkleTimer <= 0)
                {
                    _auraSparkleTimer = RandRange(0.35, 0.65);
                    SpawnMorphSparkle(1);
                }
            }
            else if (Morph.Rarity() == MorphRarity.Rare)
            {
                _auraSparkleTimer -= dt;
                if (_auraSparkleTimer <= 0)
                {
                    _auraSparkleTimer = RandRange(1.4, 2.4);
                    SpawnMorphSparkle(1);
                }
            }
        }

        private void SpawnMorphSparkle(int count)
        {
            for (int i = 0; i < count; i++)
            {
                bool isGold = Morph switch
                {
                    AxoMorph.Phoenix => true,
                    AxoMorph.Nebula => Random.Shared.Next(2) == 0,
                    AxoMorph.Biolum or AxoMorph.Crystal => false,
                    _ => true
                };
                Particles.Add(new Particle
                {
                    Kind = ParticleKind.Sparkle,
                    IsGoldSparkle = isGold,
                    Position = new Point(
                        Position.X + RandRange(-PetFrameSize.Width * 0.45, PetFrameSize.Width * 0.45),
                        Position.Y + RandRange(-PetFrameSize.Height * 0.45, PetFrameSize.Height * 0.40)
                    ),
                    Velocity = new Vector(RandRange(-10, 10) * DisplayScale, -RandRange(12, 26) * DisplayScale),
                    Lifetime = RandRange(0.9, 1.5)
                });
            }
        }

        private void KeepWithinBounds()
        {
            Rect activeUnion = _screenBounds[0];
            for (int i = 1; i < _screenBounds.Count; i++) activeUnion.Union(_screenBounds[i]);

            Rect clampRect = (_screenBounds.Count > 1 && (_isCrossingScreens || IsFollowCursor || State == PetState.Dragged))
                ? activeUnion
                : Bounds;

            double halfW = PetFrameSize.Width * 0.5;
            double halfH = PetFrameSize.Height * 0.5;
            double minX = clampRect.Left + halfW;
            double maxX = Math.Max(minX, clampRect.Right - halfW);
            double minY = clampRect.Top + halfH;
            double maxY = Math.Max(minY, clampRect.Bottom - halfH);

            double x = Position.X;
            double y = Position.Y;
            double vx = Velocity.X;
            double vy = Velocity.Y;

            if (x < minX) { x = minX; vx = Math.Abs(vx) * 0.6; }
            else if (x > maxX) { x = maxX; vx = -Math.Abs(vx) * 0.6; }

            if (y < minY) { y = minY; vy = Math.Abs(vy) * 0.6; }
            else if (y > maxY) { y = maxY; vy = -Math.Abs(vy) * 0.6; }

            Position = new Point(x, y);
            Velocity = new Vector(vx, vy);
        }

        private void DetectPetting(Point mousePx, double dt)
        {
            if (PetHitRect.Contains(mousePx))
            {
                if (_lastHoverPoint is Point prev)
                {
                    double moved = (mousePx - prev).Length / DisplayScale;
                    if (moved > 2 && moved < 90) _pettingAccumulator += moved;
                }
                _lastHoverPoint = mousePx;

                if (_pettingAccumulator > 48)
                {
                    _pettingAccumulator = 0;
                    _idleSinceInteraction = 0;
                    if (State != PetState.HappySpin)
                    {
                        State = PetState.Petted;
                        _pettedHoldTimer = 1.3;
                        if (IsCareSystemEnabled)
                        {
                            double prevHappy = Happiness;
                            double bonus = Personality == AxoPersonality.Cuddly ? 18 : 11;
                            Happiness = Math.Min(100, Happiness + bonus);
                            int reward = AxoEconomy.PetReward(Happiness - prevHappy);
                            if (reward > 0) EarnShells(reward);
                            OnStatsChanged?.Invoke();
                        }
                        if (_heartCooldown <= 0)
                        {
                            SpawnHeartBurst(1);
                            SoundManager.Shared.Play(AxoSoundEffect.Pet);
                            _heartCooldown = 0.42;
                        }
                    }
                }
            }
            else
            {
                _lastHoverPoint = null;
                _pettingAccumulator = Math.Max(0, _pettingAccumulator - dt * 40.0);
            }
        }

        private void CheckAutoSleep()
        {
            if (IsFollowCursor || IsMinimalistMode) return;
            double sleepDelay = (IsCareSystemEnabled && Personality == AxoPersonality.Dreamy) ? 28.0 : 50.0;
            if (_idleSinceInteraction > sleepDelay) StartNap();
        }

        private void UpdateBlink(double dt)
        {
            _blinkTimer -= dt;
            if (_isBlinking)
            {
                if (_blinkTimer <= 0)
                {
                    _isBlinking = false;
                    _blinkTimer = RandRange(2.8, 5.4);
                }
            }
            else if (_blinkTimer <= 0)
            {
                _isBlinking = true;
                _blinkTimer = 0.14;
            }
        }

        private void MaybeSpawnAmbientBubble(double dt)
        {
            _nextBubbleTimer -= dt;
            if (_nextBubbleTimer <= 0)
            {
                _nextBubbleTimer = IsMinimalistMode
                    ? RandRange(18.0, 34.0)
                    : (IsPowerSaverMode
                        ? RandRange(12.0, 22.0)
                        : ((IsCareSystemEnabled && Personality == AxoPersonality.Playful) ? RandRange(2.0, 4.2) : RandRange(4.0, 8.5)));
                SpawnBubble(MouthPosition());
            }
        }

        private Point MouthPosition()
        {
            double dir = FacingRight ? 1.0 : -1.0;
            return new Point(
                Position.X + dir * PetFrameSize.Width * 0.28,
                Position.Y - PetFrameSize.Height * 0.05
            );
        }

        private void SpawnBubble(Point point)
        {
            Particles.Add(new Particle
            {
                Kind = ParticleKind.Bubble,
                BubbleSizeIndex = Random.Shared.Next(3),
                Position = point,
                Velocity = new Vector(RandRange(-8, 8) * DisplayScale, -RandRange(26, 46) * DisplayScale), // Floats UP (-Y)
                Lifetime = RandRange(5.0, 9.0)
            });
        }

        private void SpawnHeartBurst(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Particles.Add(new Particle
                {
                    Kind = ParticleKind.Heart,
                    Position = new Point(
                        Position.X + RandRange(-22, 22) * DisplayScale,
                        Position.Y - PetFrameSize.Height * 0.35 - RandRange(0, 12) * DisplayScale
                    ),
                    Velocity = new Vector(RandRange(-14, 14) * DisplayScale, -RandRange(30, 48) * DisplayScale),
                    Lifetime = RandRange(1.2, 1.8)
                });
            }
        }

        private void SpawnSleepZ()
        {
            Particles.Add(new Particle
            {
                Kind = ParticleKind.SleepZ,
                Position = new Point(
                    Position.X + (FacingRight ? 18 : -18) * DisplayScale,
                    Position.Y - PetFrameSize.Height * 0.38
                ),
                Velocity = new Vector(RandRange(6, 14) * DisplayScale, -24 * DisplayScale),
                Lifetime = 2.2
            });
        }

        private FoodItem? NearestFood()
        {
            FoodItem? best = null;
            double bestDist = double.MaxValue;
            foreach (var f in Foods)
            {
                double d = (f.Position - Position).LengthSquared;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = f;
                }
            }
            return best;
        }

        private void UpdateParticles(double dt)
        {
            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                var p = Particles[i];
                p.Age += dt;
                double wobbleX = Math.Sin(ElapsedTime * 3.0 + p.WobblePhase) * 12 * DisplayScale;
                p.Position = new Point(
                    p.Position.X + (p.Velocity.X + wobbleX) * dt,
                    p.Position.Y + p.Velocity.Y * dt
                );
                if (p.Age >= p.Lifetime || p.Position.Y < Bounds.Top - 40 * DisplayScale)
                {
                    Particles.RemoveAt(i);
                }
            }
        }

        private void UpdateFoods(double dt)
        {
            for (int i = Foods.Count - 1; i >= 0; i--)
            {
                var f = Foods[i];
                f.Age += dt;
                double nx = f.Position.X + Math.Sin(ElapsedTime * 2.5 + f.WobblePhase) * 14 * DisplayScale * dt;
                double ny = f.Position.Y + f.Velocity.Y * dt;
                double floorY = Bounds.Bottom - 24 * DisplayScale;
                if (ny > floorY)
                {
                    ny = floorY;
                    f.Velocity = new Vector(f.Velocity.X, 0);
                }
                f.Position = new Point(nx, ny);
                if (f.Age > 25.0) Foods.RemoveAt(i);
            }
        }

        private void UpdateToyPearl(double dt)
        {
            if (ToyPearl == null) return;
            ToyPearl.Age += dt;
            // Windows Y-down gravity is +260!
            double vx = ToyPearl.Velocity.X * Math.Pow(0.92, dt);
            double vy = ToyPearl.Velocity.Y + 260 * DisplayScale * dt;
            double x = ToyPearl.Position.X + vx * dt;
            double y = ToyPearl.Position.Y + vy * dt;

            double pad = 22 * DisplayScale;
            if (x < Bounds.Left + pad)
            {
                x = Bounds.Left + pad;
                vx = Math.Abs(vx) * 0.85;
                ToyPearl.Bounces++;
            }
            else if (x > Bounds.Right - pad)
            {
                x = Bounds.Right - pad;
                vx = -Math.Abs(vx) * 0.85;
                ToyPearl.Bounces++;
            }

            if (y > Bounds.Bottom - pad)
            {
                y = Bounds.Bottom - pad;
                vy = -Math.Max(130 * DisplayScale, Math.Abs(vy) * 0.82);
                ToyPearl.Bounces++;
            }
            else if (y < Bounds.Top + pad)
            {
                y = Bounds.Top + pad;
                vy = Math.Abs(vy) * 0.82;
            }

            ToyPearl.Position = new Point(x, y);
            ToyPearl.Velocity = new Vector(vx, vy);

            if (ToyPearl.Age > 16.0)
            {
                Particles.Add(new Particle { Kind = ParticleKind.PopBurst, Position = ToyPearl.Position, Velocity = new Vector(0, 0), Lifetime = 0.3 });
                ToyPearl = null;
            }
        }

        private void UpdateSpeechAndCombo(double dt)
        {
            if (_bubbleComboResetTimer > 0)
            {
                _bubbleComboResetTimer -= dt;
                if (_bubbleComboResetTimer <= 0 && CurrentBubbleCombo > 0)
                {
                    CurrentBubbleCombo = 0;
                    OnStatsChanged?.Invoke();
                }
            }
            if (SpeechBanner != null)
            {
                SpeechBanner.RemainingTime -= dt;
                if (SpeechBanner.RemainingTime <= 0) SpeechBanner = null;
            }
        }

        private static double RandRange(double min, double max) => min + Random.Shared.NextDouble() * (max - min);
    }
}
