using Foundation;

namespace WrongBindingContextProbe;

// The macOS 27 SDK terminates an app that doesn't adopt the UIScene life cycle
[Register(nameof(SceneDelegate))]
public class SceneDelegate : MauiUISceneDelegate;
