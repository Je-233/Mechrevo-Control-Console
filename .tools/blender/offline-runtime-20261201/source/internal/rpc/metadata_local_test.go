package rpc

import (
	"crypto/sha256"
	"encoding/json"
	"fmt"
	"io"
	"log"
	"os"
	"strings"
	"testing"

	"git.blender.org/blender-open-data/launcher/internal/config"
	"git.blender.org/blender-open-data/launcher/internal/core"
)

func localLauncherBaseline(t *testing.T) Launcher {
	t.Helper()
	previousVersion, previousCLI, previousLogger := config.Version, config.CLI, core.DebugLogger
	config.Version, config.CLI = "3.3.0", true
	core.DebugLogger = log.New(io.Discard, "", 0)
	t.Cleanup(func() {
		config.Version, config.CLI, core.DebugLogger = previousVersion, previousCLI, previousLogger
	})

	var baseline Launcher
	err := json.Unmarshal([]byte(`{
		"label": "3.3.0",
		"url": "https://example.invalid/official-launcher.zip",
		"checksum": "9d01636a9f9cf2386289bc4ab0cf1be9cd88b65097f0664066d519a197aee236",
		"size": 123,
		"operating_system": "windows",
		"supported": true,
		"latest": true,
		"cli": true
	}`), &baseline)
	if err != nil {
		t.Fatal(err)
	}
	return baseline
}

func localLauncherTestExecutable(t *testing.T) (LauncherSHA256Checksum, SizeInBytes) {
	t.Helper()
	executable, err := os.Executable()
	if err != nil {
		t.Fatal(err)
	}
	contents, err := os.ReadFile(executable)
	if err != nil {
		t.Fatal(err)
	}
	return LauncherSHA256Checksum(fmt.Sprintf("%x", sha256.Sum256(contents))), SizeInBytes(len(contents))
}

func TestLocalLauncherIdentityFromPinnedBaseline(t *testing.T) {
	baseline := localLauncherBaseline(t)
	wantChecksum, wantSize := localLauncherTestExecutable(t)
	for _, latest := range []bool{true, false} {
		t.Run(fmt.Sprintf("baseline_latest_%t", latest), func(t *testing.T) {
			baseline.Latest = latest
			launcher, err := GetCurrentLauncher([]Launcher{baseline})
			if err != nil {
				t.Fatalf("supported pinned baseline must allow local identity: %v", err)
			}
			if launcher == nil {
				t.Fatal("missing local launcher identity")
			}
			if launcher.Label != "3.3.0+b52.offline1" || launcher.Checksum != wantChecksum {
				t.Errorf("local identity = (%q, %q), want (%q, %q)", launcher.Label, launcher.Checksum, "3.3.0+b52.offline1", wantChecksum)
			}
			if launcher.Checksum == baseline.Checksum || launcher.Size != wantSize {
				t.Errorf("local file identity must describe this executable: checksum=%q size=%d, want size=%d", launcher.Checksum, launcher.Size, wantSize)
			}
			if !launcher.CLI || launcher.OperatingSystem != core.CurrentOperatingSystem {
				t.Errorf("wrong local platform identity: CLI=%t OS=%q", launcher.CLI, launcher.OperatingSystem)
			}
			if launcher.Supported || launcher.Latest || launcher.URL.String() != "" {
				t.Errorf("local build must not inherit official support or download identity: %+v", launcher)
			}
			if config.Version != "3.3.0" {
				t.Errorf("upstream metadata version changed to %q", config.Version)
			}
		})
	}
}

func TestLocalLauncherIdentityRejectsInvalidBaseline(t *testing.T) {
	baseline := localLauncherBaseline(t)
	selfChecksum, _ := localLauncherTestExecutable(t)
	for _, name := range []string{"missing", "unsupported", "wrong_label", "wrong_os", "not_cli", "wrong_hash", "uppercase_hash", "self_hash_fallback"} {
		t.Run(name, func(t *testing.T) {
			candidate := baseline
			launchers := []Launcher{candidate}
			switch name {
			case "missing":
				launchers = nil
			case "unsupported":
				launchers[0].Supported = false
			case "wrong_label":
				launchers[0].Label = "3.2.0"
			case "wrong_os":
				launchers[0].OperatingSystem = core.OperatingSystemLinux
			case "not_cli":
				launchers[0].CLI = false
			case "wrong_hash":
				launchers[0].Checksum = "badcfcd1e556f03d85daa7913d567ce488a5bd4c05af250c150edaea4e5a3c97"
			case "uppercase_hash":
				launchers[0].Checksum = LauncherSHA256Checksum(strings.ToUpper(string(candidate.Checksum)))
			case "self_hash_fallback":
				launchers[0].Checksum = selfChecksum
			}
			launcher, err := GetCurrentLauncher(launchers)
			if err == nil || launcher != nil {
				t.Fatalf("invalid baseline accepted: launcher=%+v error=%v", launcher, err)
			}
			if _, ok := err.(*CurrentLauncherNotSupportedError); !ok {
				t.Errorf("wrong rejection type: %T: %v", err, err)
			}
		})
	}
}

func TestLocalLauncherIdentityBenchmarkJSON(t *testing.T) {
	baseline := localLauncherBaseline(t)
	wantChecksum, _ := localLauncherTestExecutable(t)
	launcher, err := GetCurrentLauncher([]Launcher{baseline})
	if err != nil {
		t.Fatal(err)
	}
	encoded, err := json.Marshal(&BenchmarkResult{Launcher: *launcher})
	if err != nil {
		t.Fatal(err)
	}
	var output struct {
		Launcher struct {
			Label    string `json:"label"`
			Checksum string `json:"checksum"`
		} `json:"benchmark_launcher"`
	}
	if err := json.Unmarshal(encoded, &output); err != nil {
		t.Fatal(err)
	}
	if output.Launcher.Label != "3.3.0+b52.offline1" || output.Launcher.Checksum != string(wantChecksum) {
		t.Fatalf("benchmark JSON lost local identity: %s", encoded)
	}
}

func TestLocalLauncherIdentityUserAgent(t *testing.T) {
	if DefaultConfig.UserAgent != "Blender Benchmark Launcher 3.3.0+b52.offline1" {
		t.Fatalf("User-Agent must identify the local fork: %q", DefaultConfig.UserAgent)
	}
}
