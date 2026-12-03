package rpc

import (
	"net/http"
	"net/url"
	"os"
	"path/filepath"
	"strings"
	"testing"

	"git.blender.org/blender-open-data/launcher/internal/core"
)

func offlineRPCConfig(t *testing.T) (Config, *blockedSubmissionTransport) {
	t.Helper()
	localLauncherBaseline(t)
	transport := &blockedSubmissionTransport{}
	previous := http.DefaultTransport
	http.DefaultTransport = transport
	t.Cleanup(func() { http.DefaultTransport = previous })
	requestConfig := DefaultConfig
	requestConfig.Client.Transport = transport
	return requestConfig, transport
}

func offlineMetadataPath(t *testing.T) string {
	t.Helper()
	executable, err := os.Executable()
	if err != nil {
		t.Fatal(err)
	}
	path := filepath.Join(filepath.Dir(executable), "metadata.json")
	if _, err := os.Stat(path); !os.IsNotExist(err) {
		t.Fatalf("test metadata path must be unused: %s: %v", path, err)
	}
	t.Cleanup(func() {
		if err := os.Remove(path); err != nil && !os.IsNotExist(err) {
			t.Error(err)
		}
	})
	return path
}

func TestOfflineMetadataUsesExecutableDirectoryAndPinnedAssets(t *testing.T) {
	requestConfig, transport := offlineRPCConfig(t)
	fixture, err := os.ReadFile(filepath.Join("..", "..", "..", "metadata.json"))
	if err != nil {
		t.Fatal(err)
	}
	path := offlineMetadataPath(t)
	if err := os.WriteFile(path, fixture, 0600); err != nil {
		t.Fatal(err)
	}
	previousDirectory, err := os.Getwd()
	if err != nil {
		t.Fatal(err)
	}
	unrelatedDirectory := t.TempDir()
	if err := os.WriteFile(filepath.Join(unrelatedDirectory, "metadata.json"), []byte("wrong working-directory metadata"), 0600); err != nil {
		t.Fatal(err)
	}
	if err := os.Chdir(unrelatedDirectory); err != nil {
		t.Fatal(err)
	}
	t.Cleanup(func() {
		if err := os.Chdir(previousDirectory); err != nil {
			t.Error(err)
		}
	})
	t.Setenv("PROCESSOR_IDENTIFIER", "Intel64")

	launchers, versions, err := GetMetaData(requestConfig)
	if transport.calls != 0 {
		t.Errorf("local metadata attempted %d HTTP requests", transport.calls)
	}
	if err != nil {
		t.Fatalf("fixed local metadata was rejected: %v", err)
	}
	launcher, err := GetCurrentLauncher(launchers)
	if err != nil || launcher == nil {
		t.Fatalf("official 3.3.0 baseline did not allow this local build: %v, %v", launcher, err)
	}
	if launcher.Label != "3.3.0+b52.offline1" || launcher.Supported {
		t.Fatalf("wrong local launcher identity: %+v", launcher)
	}
	var selected []BlenderVersion
	for _, version := range FilterSupportedBlenderVersions(versions) {
		if version.Label == "5.2.0" {
			selected = append(selected, version)
		}
	}
	if len(selected) != 1 {
		t.Fatalf("expected one Windows x64 5.2.0 version, got %d", len(selected))
	}
	version := selected[0]
	if version.OperatingSystem != core.OperatingSystemWindows || version.Architecture != core.ArchitectureX64 ||
		version.Checksum != "2d184b626c001692c362291911293b6a297179d618d95e9e9192c3a80318adc4" {
		t.Fatalf("5.2.0 no longer matches the Windows x64 b52 cache: %+v", version)
	}
	if version.BenchmarkScript.Label != "3.1.2" || version.BenchmarkScript.Checksum != "2881a9f160a24ccd4282e43b861bd727e33562a4a230401343b590d10e890272" {
		t.Fatalf("benchmark script cache identity changed: %+v", version.BenchmarkScript)
	}
	wantScenes := map[SceneLabel]SceneSHA256Checksum{
		"monster":   "8ff812a02f720433de1403dab447be9541eecca71cc919224a7790d017c1b2ce",
		"junkshop":  "f5515a21a1337b908212d8d76733530df83014464a24c585ab7b96000da0cdce",
		"classroom": "936f0a528f03eba291c67ea87743a0ebde58938fb87471b262721b89b46b875d",
	}
	if len(version.AvailableScenes) != len(wantScenes) {
		t.Fatalf("expected exactly three scenes, got %d", len(version.AvailableScenes))
	}
	for _, scene := range version.AvailableScenes {
		if checksum, ok := wantScenes[scene.Label]; !ok || checksum != scene.Checksum {
			t.Errorf("scene cache identity changed: %+v", scene)
		}
		delete(wantScenes, scene.Label)
	}
	if len(wantScenes) != 0 {
		t.Errorf("missing scenes: %v", wantScenes)
	}
}

func TestOfflineMetadataRejectsMissingChangedAndMalformedFiles(t *testing.T) {
	fixture, err := os.ReadFile(filepath.Join("..", "..", "..", "metadata.json"))
	if err != nil {
		t.Fatal(err)
	}
	changed := append([]byte(nil), fixture...)
	changed[len(changed)-1] ^= 1
	for _, test := range []struct {
		name string
		data []byte
	}{
		{"missing", nil},
		{"changed-byte", changed},
		{"invalid-json", []byte("{broken")},
		{"wrong-envelope", []byte(`{"message_type":"token","message":{}}`)},
	} {
		t.Run(test.name, func(t *testing.T) {
			requestConfig, transport := offlineRPCConfig(t)
			path := offlineMetadataPath(t)
			if test.data != nil {
				if err := os.WriteFile(path, test.data, 0600); err != nil {
					t.Fatal(err)
				}
			}
			launchers, versions, err := GetMetaData(requestConfig)
			if err == nil || launchers != nil || versions != nil {
				t.Errorf("invalid local metadata accepted: launchers=%v versions=%v err=%v", launchers, versions, err)
			} else if !strings.Contains(err.Error(), path) {
				t.Errorf("error omits local metadata path %q: %v", path, err)
			}
			if test.data != nil && err != nil && !strings.Contains(strings.ToLower(err.Error()), "sha256") {
				t.Errorf("changed bytes must fail the fixed SHA256 check: %v", err)
			}
			if transport.calls != 0 {
				t.Errorf("invalid metadata attempted %d HTTP requests", transport.calls)
			}
		})
	}
}

func TestOfflineAssetCachePreservesLookupAndNeverDownloads(t *testing.T) {
	version := BlenderVersion{Label: "5.2.0", Checksum: "12345678abcdef", URL: url.URL{Scheme: "https", Host: "example.invalid", Path: "/blender.zip"}}
	script := BenchmarkScript{Label: "3.1.2", Checksum: "script-checksum", URL: url.URL{Scheme: "https", Host: "example.invalid", Path: "/script.tar.gz"}}
	scene := Scene{Label: "monster", Checksum: "scene-checksum", URL: url.URL{Scheme: "https", Host: "example.invalid", Path: "/scene.tar.bz2"}}
	for _, asset := range []struct {
		name, label, directory, filename string
		get                              func(Config, chan DownloadProgress) (string, error)
	}{
		{"blender", "5.2.0", filepath.Join("blender-versions", "12345678"), "blender.exe", func(config Config, progress chan DownloadProgress) (string, error) {
			path, err := GetBlenderVersion(config, version, progress)
			if path == nil {
				return "", err
			}
			return string(*path), err
		}},
		{"script", "3.1.2", filepath.Join("benchmark-scripts", "script-checksum"), "main.py", func(config Config, progress chan DownloadProgress) (string, error) {
			path, err := GetBenchmarkScript(config, script, progress)
			if path == nil {
				return "", err
			}
			return string(*path), err
		}},
		{"scene", "monster", filepath.Join("scenes", "scene-checksum"), "main.blend", func(config Config, progress chan DownloadProgress) (string, error) {
			path, err := GetScene(config, scene, progress)
			if path == nil {
				return "", err
			}
			return string(*path), err
		}},
	} {
		for _, state := range []string{"missing", "missing-marker", "missing-file", "ambiguous", "valid"} {
			t.Run(asset.name+"/"+state, func(t *testing.T) {
				requestConfig, transport := offlineRPCConfig(t)
				cache := t.TempDir()
				t.Setenv("LOCALAPPDATA", cache)
				directory := filepath.Join(cache, "blender-benchmark-launcher", asset.directory)
				wantPath := filepath.Join(directory, "s", asset.filename)
				files := map[string]string{}
				if state != "missing" {
					files[filepath.Join(directory, "existing.sentinel")] = "keep existing cache"
					if state != "missing-marker" {
						files[filepath.Join(directory, "valid.launcher")] = "existing marker"
					}
					if state != "missing-file" {
						files[wantPath] = "ordinary fixture; never executed"
					}
					if state == "ambiguous" {
						files[filepath.Join(directory, "other", asset.filename)] = "second fixture; never executed"
					}
				}
				for path, content := range files {
					if err := os.MkdirAll(filepath.Dir(path), 0700); err != nil {
						t.Fatal(err)
					}
					if err := os.WriteFile(path, []byte(content), 0600); err != nil {
						t.Fatal(err)
					}
				}
				progress := make(chan DownloadProgress)
				got, err := asset.get(requestConfig, progress)
				if state == "valid" {
					if err != nil || got != wantPath {
						t.Errorf("valid lookup = %q, %v; want %q", got, err, wantPath)
					}
				} else if err == nil || got != "" {
					t.Errorf("invalid cache accepted: %q, %v", got, err)
				} else if !strings.Contains(err.Error(), directory) || !strings.Contains(err.Error(), asset.label) {
					t.Errorf("error must identify asset %q and cache %q: %v", asset.label, directory, err)
				}
				if transport.calls != 0 {
					t.Errorf("cache lookup attempted %d HTTP requests", transport.calls)
				}
				for path, content := range files {
					got, err := os.ReadFile(path)
					if err != nil || string(got) != content {
						t.Errorf("existing cache file changed: %s: %q, %v", path, got, err)
					}
				}
				if state == "missing" {
					if _, err := os.Stat(directory); !os.IsNotExist(err) {
						t.Errorf("missing asset directory created: %v", err)
					}
				}
				select {
				case _, ok := <-progress:
					if ok {
						t.Error("unexpected download progress")
					}
				default:
					t.Error("progress channel was not closed")
				}
			})
		}
	}
}
