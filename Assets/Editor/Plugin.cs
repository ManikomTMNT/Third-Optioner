#if (UNITY_EDITOR)

using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Security;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using Debug = UnityEngine.Debug;

namespace WakaTime {
  [InitializeOnLoad]
  public class Plugin {
    public const string API_KEY_PREF = "WakaTime/APIKey";
    public const string API_URL_PREF = "WakaTime/APIUrl";
    public const string ENABLED_PREF = "WakaTime/Enabled";
    public const string DEBUG_PREF = "WakaTime/Debug";
    public const string WAKATIME_PROJECT_FILE = ".wakatime-project";

    public static string ProjectName { get; private set; }

    private static string _apiKey = "";
    private static string _apiUrl = "https://hackatime.hackclub.com/api/hackatime/v1/";
    private static bool _enabled = true;
    private static bool _debug = true;

    private const string URL_PREFIX = "https://hackatime.hackclub.com/api/hackatime/v1/";
    private const int HEARTBEAT_COOLDOWN = 120;
    private const float MIN_HEARTBEAT_INTERVAL_SECONDS = 10f;

    private static readonly HttpClient _httpClient = new HttpClient(new HttpClientHandler {
      ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
        errors == SslPolicyErrors.None ||
        message?.RequestUri?.Host == "hackatime.hackclub.com"
    }) {
      Timeout = TimeSpan.FromSeconds(10)
    };

    private static HeartbeatResponse _lastHeartbeat;
    private static float _lastHeartbeatCompletedAt;
    private static bool _heartbeatRequestInFlight;
    private static bool _cooldownActive;
    private static bool _pendingHeartbeatRequested;
    private static bool _pendingFromSave;

    static Plugin() {
      Initialize();
    }

    public static void Initialize() {
      if (EditorPrefs.HasKey(ENABLED_PREF))
        _enabled = EditorPrefs.GetBool(ENABLED_PREF);

      if (EditorPrefs.HasKey(DEBUG_PREF))
        _debug = EditorPrefs.GetBool(DEBUG_PREF);

      if (!_enabled) {
        if (_debug) Debug.Log("<HackaTime> Explicitly disabled, skipping initialization...");
        return;
      }

      if (EditorPrefs.HasKey(API_KEY_PREF)) {
        _apiKey = EditorPrefs.GetString(API_KEY_PREF).Trim();
      }

      if (EditorPrefs.HasKey(API_URL_PREF)) {
        _apiUrl = EditorPrefs.GetString(API_URL_PREF).Trim();
      }

      if (_apiKey == string.Empty) {
        Debug.LogWarning("<HackaTime> API key is not set, skipping initialization...");
        return;
      }

      if (_apiUrl == string.Empty) {
        Debug.LogWarning("<HackaTime> API URL is not set, skipping initialization...");
        return;
      }

      ProjectName = GetProjectName();

      if (_debug) Debug.Log("<HackaTime> Initializing...");

      SendHeartbeat();
      LinkCallbacks();
    }

    /// <summary>
    /// Reads .wakatime-project file
    /// <seealso cref="https://wakatime.com/faq#rename-projects"/>
    /// </summary>
    /// <returns>Lines of .wakatime-project or null if file not found</returns>
    public static string[] GetProjectFile() =>
      !File.Exists(WAKATIME_PROJECT_FILE) ? null : File.ReadAllLines(WAKATIME_PROJECT_FILE);

    /// <summary>
    /// Rewrites o creates new .wakatime-project file with given lines
    /// <seealso cref="https://wakatime.com/faq#rename-projects"/>
    /// </summary>
    /// <example>
    /// <code>
    /// project-override-name
    /// branch-override-name
    /// </code>
    /// </example>
    /// <param name="content"></param>
    public static void SetProjectFile(string[] content) {
      File.WriteAllLines(WAKATIME_PROJECT_FILE, content);
    }

    [Serializable]
    struct Response<T> {
      public string error;
      public T data;
    }

    [Serializable]
    struct HeartbeatResponse {
      public string id;
      public string entity;
      public string type;
      public float time;
    }

    struct Heartbeat {
      public string entity;
      public string type;
      public float time;
      public string project;
      public string branch;
      public string plugin;
      public string language;
      public bool is_write;
      public bool is_debugging;

      public Heartbeat(string file, bool save = false) {
        entity = file == string.Empty ? "Unsaved Scene" : file;
        type = "file";
        time = (float) DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalSeconds;
        project = ProjectName;
        plugin = "unity-hackatime";
        branch = "main";
        language = "unity";
        is_write = save;
        is_debugging = _debug;
      }
    }

    static async void SendHeartbeat(bool fromSave = false) {
      if (_debug) Debug.Log("<HackaTime> Sending heartbeat...");

      if (_heartbeatRequestInFlight || _cooldownActive) {
        _pendingHeartbeatRequested = true;
        _pendingFromSave |= fromSave;
        if (_debug) Debug.Log("<HackaTime> Queue heartbeat after cooldown");
        return;
      }

      var currentScene = EditorSceneManager.GetActiveScene().path;
      var file = currentScene != string.Empty
        ? Application.dataPath + "/" + currentScene.Substring("Assets/".Length)
        : string.Empty;

      var heartbeat = new Heartbeat(file, fromSave);

      if ((heartbeat.time - _lastHeartbeat.time < HEARTBEAT_COOLDOWN) && !fromSave &&
        (heartbeat.entity == _lastHeartbeat.entity)) {
        if (_debug) Debug.Log("<HackaTime> Skip this heartbeat");
        return;
      }

      var heartbeatJSON = JsonUtility.ToJson(heartbeat);
      var baseUrl = _apiUrl.Trim().TrimEnd('/');
      var url = $"{baseUrl}/users/current/heartbeats?api_key={Uri.EscapeDataString(_apiKey.Trim())}";

      _heartbeatRequestInFlight = true;
      string responseText = string.Empty;

      try {
        using var content = new StringContent(heartbeatJSON, Encoding.UTF8, "application/json");
        using var httpResponse = await _httpClient.PostAsync(url, content);
        responseText = await httpResponse.Content.ReadAsStringAsync();

        if (!httpResponse.IsSuccessStatusCode) {
          Debug.LogWarning(
            $"<HackaTime> Failed: code={(int)httpResponse.StatusCode}, reason={httpResponse.ReasonPhrase}, body={responseText}");
          return;
        }
      }
      catch (Exception ex) {
        var curlResult = await SendWithCurlFallbackAsync(url, heartbeatJSON);
        if (!curlResult.ok) {
          var rootMsg = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
          Debug.LogWarning($"<HackaTime> SSL/Network error ({rootMsg}) and curl fallback failed ({curlResult.output}).");
          return;
        }
        responseText = curlResult.output;
      }

      finally {
        _lastHeartbeatCompletedAt = (float) DateTime.UtcNow.Subtract(new DateTime(1970, 1, 1)).TotalSeconds;
        _heartbeatRequestInFlight = false;
      }

      if (string.IsNullOrEmpty(responseText)) {
        if (_debug) Debug.Log("<HackaTime> Sent heartbeat (empty response body)");
      } else {
        if (_debug)
          Debug.Log("<HackaTime> Got response\n" + responseText);
        var response = JsonUtility.FromJson<Response<HeartbeatResponse>>(responseText);

        if (!string.IsNullOrEmpty(response.error)) {
          if (response.error == "Duplicate") {
            if (_debug) Debug.LogWarning("<HackaTime> Duplicate heartbeat");
          } else {
            Debug.LogError(
              "<HackaTime> Failed to send heartbeat to HackaTime!\n" +
              response.error);
          }
        } else {
          if (_debug) Debug.Log("<HackaTime> Sent heartbeat!");
          _lastHeartbeat = response.data;
        }
      }

      _cooldownActive = true;
      await Task.Delay(TimeSpan.FromSeconds(MIN_HEARTBEAT_INTERVAL_SECONDS));
      _cooldownActive = false;
      if (_pendingHeartbeatRequested) {
        var pf = _pendingFromSave;
        _pendingHeartbeatRequested = false;
        _pendingFromSave = false;
        SendHeartbeat(pf);
      }
    }
    private static async Task<(bool ok, string output)> SendWithCurlFallbackAsync(string url, string jsonBody) {
      try {
#if UNITY_EDITOR_WIN
        var opensslPath = @"C:\Program Files\Git\usr\bin\openssl.exe";
        if (File.Exists(opensslPath)) {
          var uri = new Uri(url);
          var rawHttpRequest =
            $"POST {uri.PathAndQuery} HTTP/1.0\r\n" +
            $"Host: {uri.Host}\r\n" +
            "Content-Type: application/json\r\n" +
            $"Content-Length: {Encoding.UTF8.GetByteCount(jsonBody)}\r\n" +
            "Connection: close\r\n\r\n" +
            jsonBody;


          var psi = new ProcessStartInfo {
            FileName = opensslPath,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
          };
          psi.ArgumentList.Add("s_client");
          psi.ArgumentList.Add("-quiet");
          psi.ArgumentList.Add("-connect");
          psi.ArgumentList.Add($"{uri.Host}:443");
          psi.ArgumentList.Add("-servername");
          psi.ArgumentList.Add(uri.Host);

          using var proc = Process.Start(psi);
          if (proc == null) return (false, "Failed to start openssl.exe");

          await proc.StandardInput.WriteAsync(rawHttpRequest);
          proc.StandardInput.Close();

          var stdoutTask = proc.StandardOutput.ReadToEndAsync();
          var stderrTask = proc.StandardError.ReadToEndAsync();
          await Task.Run(() => proc.WaitForExit(12000));

          var stdout = await stdoutTask;
          var stderr = await stderrTask;

          var headerEnd = stdout.IndexOf("\r\n\r\n", StringComparison.Ordinal);
          if (headerEnd >= 0) {
            var headers = stdout.Substring(0, headerEnd);
            var body = stdout.Substring(headerEnd + 4).Trim();
            var jsonStart = body.IndexOf('{');
            var jsonEnd = body.LastIndexOf('}');
            if (jsonStart >= 0 && jsonEnd >= jsonStart) {
              body = body.Substring(jsonStart, jsonEnd - jsonStart + 1);
            }
            if (headers.StartsWith("HTTP/1.1 2") || headers.StartsWith("HTTP/1.0 2")) {
              return (true, body);
            }
            return (false, $"{headers.Split('\n')[0].Trim()}: {body}");
          }

          return (false, string.IsNullOrWhiteSpace(stderr) ? stdout : stderr);
        }
#endif
        return (false, "OpenSSL not found at C:\\Program Files\\Git\\usr\\bin\\openssl.exe");
      } catch (Exception ex) {
        return (false, ex.Message);
      }
    }

    [DidReloadScripts]
    static void OnScriptReload() {
      Initialize();
    }

    static void OnPlaymodeStateChanged(PlayModeStateChange change) {
      SendHeartbeat();
    }

    static void OnPropertyContextMenu(GenericMenu menu, SerializedProperty property) {
      SendHeartbeat();
    }

    static void OnHierarchyWindowChanged() {
      SendHeartbeat();
    }

    static void OnSceneSaved(Scene scene) {
      SendHeartbeat(true);
    }

    static void OnSceneOpened(Scene scene, OpenSceneMode mode) {
      SendHeartbeat();
    }

    static void OnSceneClosing(Scene scene, bool removingScene) {
      SendHeartbeat();
    }

    static void OnSceneCreated(Scene scene, NewSceneSetup setup, NewSceneMode mode) {
      SendHeartbeat();
    }

    static void LinkCallbacks(bool clean = false) {
      if (clean) {
        EditorApplication.playModeStateChanged -= OnPlaymodeStateChanged;
        EditorApplication.contextualPropertyMenu -= OnPropertyContextMenu;
        #if UNITY_2018_1_OR_NEWER
          EditorApplication.hierarchyChanged -= OnHierarchyWindowChanged;
        #else
          EditorApplication.hierarchyWindowChanged -= OnHierarchyWindowChanged;
        #endif
        EditorSceneManager.sceneSaved -= OnSceneSaved;
        EditorSceneManager.sceneOpened -= OnSceneOpened;
        EditorSceneManager.sceneClosing -= OnSceneClosing;
        EditorSceneManager.newSceneCreated -= OnSceneCreated;
      }

      EditorApplication.playModeStateChanged += OnPlaymodeStateChanged;
      EditorApplication.contextualPropertyMenu += OnPropertyContextMenu;
      #if UNITY_2018_1_OR_NEWER
        EditorApplication.hierarchyChanged += OnHierarchyWindowChanged;
      #else
        EditorApplication.hierarchyWindowChanged += OnHierarchyWindowChanged;
      #endif
      EditorSceneManager.sceneSaved += OnSceneSaved;
      EditorSceneManager.sceneOpened += OnSceneOpened;
      EditorSceneManager.sceneClosing += OnSceneClosing;
      EditorSceneManager.newSceneCreated += OnSceneCreated;
    }

    /// <summary>
    /// Project name for sending <see cref="Heartbeat"/>
    /// </summary>
    /// <returns><see cref="Application.productName"/> or first line of .wakatime-project</returns>
    private static string GetProjectName() =>
      File.Exists(WAKATIME_PROJECT_FILE)
        ? File.ReadAllLines(WAKATIME_PROJECT_FILE)[0]
        : Application.productName;
  }
}

#endif
