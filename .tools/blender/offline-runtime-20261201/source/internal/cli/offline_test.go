package cli

import (
	"errors"
	"io"
	"log"
	"net"
	"net/http"
	"os"
	"path/filepath"
	"reflect"
	"strings"
	"testing"

	"git.blender.org/blender-open-data/launcher/internal/config"
	"git.blender.org/blender-open-data/launcher/internal/core"
	"git.blender.org/blender-open-data/launcher/internal/rpc"
	"github.com/gorilla/websocket"
)

func offlineCLI(t *testing.T) *rejectingTransport {
	t.Helper()
	previousVersion, previousCLI := config.Version, config.CLI
	previousDebug, previousDisplay, previousOutput := core.DebugLogger, core.DisplayLogger, core.OutputLogger
	previousConfig, previousTransport := rpc.DefaultConfig, http.DefaultTransport
	previousBlender, previousScript, previousSubmit, previousLabel := blenderExecutableFlag, benchmarkScriptFlag, submitFlag, blenderVersionFlag
	config.Version, config.CLI = "3.3.0", true
	core.DebugLogger = log.New(io.Discard, "", 0)
	core.DisplayLogger, core.OutputLogger = core.DebugLogger, core.DebugLogger
	transport := &rejectingTransport{}
	rpc.DefaultConfig.Client.Transport, http.DefaultTransport = transport, transport
	blenderExecutableFlag, benchmarkScriptFlag, submitFlag, blenderVersionFlag = "", "", false, "5.2.0"
	t.Setenv("LOCALAPPDATA", t.TempDir())
	t.Setenv("APPDATA", t.TempDir())
	t.Setenv("PROCESSOR_IDENTIFIER", "Intel64")
	t.Cleanup(func() {
		config.Version, config.CLI = previousVersion, previousCLI
		core.DebugLogger, core.DisplayLogger, core.OutputLogger = previousDebug, previousDisplay, previousOutput
		rpc.DefaultConfig, http.DefaultTransport = previousConfig, previousTransport
		blenderExecutableFlag, benchmarkScriptFlag, submitFlag, blenderVersionFlag = previousBlender, previousScript, previousSubmit, previousLabel
		if transport.calls != 0 {
			t.Errorf("CLI attempted %d HTTP requests", transport.calls)
		}
	})
	fixture, err := os.ReadFile(filepath.Join("..", "..", "..", "metadata.json"))
	if err != nil {
		t.Fatal(err)
	}
	executable, err := os.Executable()
	if err != nil {
		t.Fatal(err)
	}
	path := filepath.Join(filepath.Dir(executable), "metadata.json")
	if _, err := os.Stat(path); !os.IsNotExist(err) {
		t.Fatalf("test metadata path already exists: %v", err)
	}
	if err := os.WriteFile(path, fixture, 0600); err != nil {
		t.Fatal(err)
	}
	t.Cleanup(func() {
		if err := os.Remove(path); err != nil {
			t.Error(err)
		}
	})
	return transport
}

func writeOfflineCLIFixture(t *testing.T, path string) {
	t.Helper()
	if err := os.MkdirAll(filepath.Dir(path), 0700); err != nil {
		t.Fatal(err)
	}
	if err := os.WriteFile(path, []byte("ordinary fixture; never executed"), 0600); err != nil {
		t.Fatal(err)
	}
}

func TestOfflinePreparationCommandsUseExistingCache(t *testing.T) {
	offlineCLI(t)
	_, versions, err := getMetaData()
	if err != nil {
		t.Fatal(err)
	}
	version, err := findBlenderVersion("5.2.0", versions)
	if err != nil {
		t.Fatal(err)
	}
	cache := filepath.Join(os.Getenv("LOCALAPPDATA"), "blender-benchmark-launcher")
	blender := filepath.Join(cache, "blender-versions", "2d184b62")
	script := filepath.Join(cache, "benchmark-scripts", string(version.BenchmarkScript.Checksum))
	for _, path := range []string{filepath.Join(blender, "s", "blender.exe"), filepath.Join(blender, "valid.launcher"), filepath.Join(script, "s", "main.py"), filepath.Join(script, "valid.launcher")} {
		writeOfflineCLIFixture(t, path)
	}
	for _, scene := range version.AvailableScenes {
		directory := filepath.Join(cache, "scenes", string(scene.Checksum))
		writeOfflineCLIFixture(t, filepath.Join(directory, "s", "main.blend"))
		writeOfflineCLIFixture(t, filepath.Join(directory, "valid.launcher"))
	}
	if err := runBlenderDownload(blenderDownloadCommand, []string{"5.2.0"}); err != nil {
		t.Fatalf("local Blender/script preparation failed: %v", err)
	}
	if err := runScenesDownload(scenesDownloadCommand, []string{"monster", "junkshop", "classroom"}); err != nil {
		t.Fatalf("local scene preparation failed: %v", err)
	}
}

func TestOfflinePreparationCommandsRejectMissingCache(t *testing.T) {
	for _, asset := range []string{"blender", "script", "scene"} {
		t.Run(asset, func(t *testing.T) {
			offlineCLI(t)
			cache := filepath.Join(os.Getenv("LOCALAPPDATA"), "blender-benchmark-launcher")
			blender := filepath.Join(cache, "blender-versions", "2d184b62")
			directory, label := blender, "5.2.0"
			if asset == "script" {
				writeOfflineCLIFixture(t, filepath.Join(blender, "s", "blender.exe"))
				writeOfflineCLIFixture(t, filepath.Join(blender, "valid.launcher"))
				directory, label = filepath.Join(cache, "benchmark-scripts", "2881a9f160a24ccd4282e43b861bd727e33562a4a230401343b590d10e890272"), "3.1.2"
			} else if asset == "scene" {
				directory, label = filepath.Join(cache, "scenes", "8ff812a02f720433de1403dab447be9541eecca71cc919224a7790d017c1b2ce"), "monster"
			}
			sentinel := filepath.Join(directory, "existing.sentinel")
			writeOfflineCLIFixture(t, sentinel)
			var err error
			if asset == "scene" {
				err = runScenesDownload(scenesDownloadCommand, []string{"monster"})
			} else {
				err = runBlenderDownload(blenderDownloadCommand, []string{"5.2.0"})
			}
			if err == nil || !strings.Contains(err.Error(), directory) || !strings.Contains(err.Error(), label) {
				t.Errorf("missing local asset was not identified: %v", err)
			}
			contents, readErr := os.ReadFile(sentinel)
			if readErr != nil || string(contents) != "ordinary fixture; never executed" {
				t.Errorf("preparation modified existing cache: %q, %v", contents, readErr)
			}
		})
	}
}

func TestOfflineBenchmarkKeepsOverridesAndSceneSelection(t *testing.T) {
	offlineCLI(t)
	directory := t.TempDir()
	blenderExecutableFlag, benchmarkScriptFlag = filepath.Join(directory, "blender.exe"), filepath.Join(directory, "main.py")
	writeOfflineCLIFixture(t, blenderExecutableFlag)
	writeOfflineCLIFixture(t, benchmarkScriptFlag)
	err := runBenchmarkCommand(benchmarkCommand, []string{"unknown-scene"})
	var unknown *UnknownSceneError
	if !errors.As(err, &unknown) || !reflect.DeepEqual(unknown.ValidLabels, []string{"monster", "junkshop", "classroom"}) {
		t.Fatalf("explicit paths did not reach the original scene selection: %v", err)
	}
	err = runBenchmarkCommand(benchmarkCommand, []string{"monster"})
	var broken *rpc.BrokenSceneError
	if !errors.As(err, &broken) || broken.Scene.Label != "monster" {
		t.Fatalf("missing scene did not stop benchmark before process launch: %v", err)
	}
}

func TestOfflineInteractiveSubmitRejectsBeforeAuthentication(t *testing.T) {
	offlineCLI(t)
	previousDialer := websocket.DefaultDialer
	dials := 0
	websocket.DefaultDialer = &websocket.Dialer{NetDial: func(_, _ string) (net.Conn, error) {
		dials++
		return nil, errors.New("test blocks socket access")
	}}
	t.Cleanup(func() { websocket.DefaultDialer = previousDialer })
	result, err := submitResults(rpc.Launcher{Label: "3.3.0+b52.offline1", Supported: false}, nil)
	if err == nil || result != nil || !strings.Contains(err.Error(), "cannot submit") || dials != 0 {
		t.Fatalf("local submission must stop before authentication: result=%v error=%v socket attempts=%d", result, err, dials)
	}
}
