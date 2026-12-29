namespace Dashboard;

public partial class MainViewModel(
    LeapMotionViewModel leapMotionVm,
    SmartEyeViewModel smartEyeVm,
    SoundPlayerViewModel soundPlayerVm,
    ScreenViewModel screenVm,
    PointingViewModel pointingVm,
    TensionRViewModel tensionRVm,
    StreamDeckViewModel streamDeckVm,
    DrivingViewModel drivingVm,
    TobiiEyeXViewModel tobiiEyeXVm,
    CameraViewModel cameraVm,
    CarlaTelViewModel carlaTelVm,
    CarlaLibViewModel carlaLibVm)
{
    public LeapMotionViewModel LeapMotion { get; } = leapMotionVm;
    public SmartEyeViewModel SmartEye { get; } = smartEyeVm;
    public SoundPlayerViewModel SoundPlayer { get; } = soundPlayerVm;
    public ScreenViewModel Screen { get; } = screenVm;
    public PointingViewModel Pointing { get; } = pointingVm;
    public TensionRViewModel TensionR { get; } = tensionRVm;
    public StreamDeckViewModel StreamDeck { get; } = streamDeckVm;
    public DrivingViewModel Driving { get; } = drivingVm;
    public TobiiEyeXViewModel TobiiEyeX { get; } = tobiiEyeXVm;
    public CameraViewModel Camera { get; } = cameraVm;
    public CarlaTelViewModel CarlaTel { get; } = carlaTelVm;
    public CarlaLibViewModel CarlaLib { get; } = carlaLibVm;
}
