using UnityEngine;
using UnityEngine.Advertisements;

public class AddsBanner : MonoBehaviour
{
    static bool _wanted;
    static bool _loading;
    static bool _isVisible;

    public void ShowBanner()
    {
        _wanted = true;
        if (!Advertisement.isInitialized)
        {
            return;
        }
        if (_isVisible || _loading)
        {
            return;
        }
        _loading = true;
        Advertisement.Banner.SetPosition(BannerPosition.BOTTOM_CENTER);
        Advertisement.Banner.Load(AdsManager.bannerAndroid, new BannerLoadOptions
        {
            loadCallback = OnBannerLoaded,
            errorCallback = OnBannerError
        });
    }

    public void HideBanner()
    {
        _wanted = false;
        if (!Advertisement.isInitialized)
        {
            return;
        }
        Advertisement.Banner.Hide(true);
        _isVisible = false;
    }

    static void OnBannerLoaded()
    {
        _loading = false;
        if (!_wanted)
        {
            Advertisement.Banner.Hide(true);
            return;
        }
        Advertisement.Banner.Show(AdsManager.bannerAndroid);
        _isVisible = true;
    }

    static void OnBannerError(string message)
    {
        Debug.Log("Banner error: " + message);
        _loading = false;
        _isVisible = false;
    }
}
