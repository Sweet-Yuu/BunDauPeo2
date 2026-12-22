using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;

namespace BunDauPeo.EditorTools
{
    // Kiểm dùng chung cho AndroidBuild và WebGLBuild.
    public static class BuildChecks
    {
        // null = String Table sẽ được đóng gói cùng bản build; không thì bản build không có chữ.
        internal static string AddressablesProblem()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            return settings != null && settings.BuildAddressablesWithPlayerBuild == AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer
                ? null
                : "Addressables chưa đặt 'Build Addressables on Player Build': bản build sẽ không có chữ.";
        }
    }
}
