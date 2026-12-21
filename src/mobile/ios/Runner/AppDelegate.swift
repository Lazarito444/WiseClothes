import Flutter
import UIKit

@main
@objc class AppDelegate: FlutterAppDelegate, FlutterImplicitEngineDelegate {
  override func application(
    _ application: UIApplication,
    didFinishLaunchingWithOptions launchOptions: [UIApplication.LaunchOptionsKey: Any]?
  ) -> Bool {
    return super.application(application, didFinishLaunchingWithOptions: launchOptions)
  }

  func didInitializeImplicitFlutterEngine(_ engineBridge: FlutterImplicitEngineBridge) {
    GeneratedPluginRegistrant.register(with: engineBridge.pluginRegistry)
    let controller = engineBridge.applicationRegistrar.messenger
    let channel = FlutterMethodChannel(
      name: "wiseclothes/timezone",
      binaryMessenger: controller)
    channel.setMethodCallHandler { call, result in
      if call.method == "getLocalTimezone" {
        result(NSTimeZone.local.identifier)
      } else {
        result(FlutterMethodNotImplemented)
      }
    }
  }
}
