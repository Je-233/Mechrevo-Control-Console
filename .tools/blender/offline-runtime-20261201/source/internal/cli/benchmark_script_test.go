package cli

import (
	"io"
	"log"
	"os"
	"path/filepath"
	"testing"

	"git.blender.org/blender-open-data/launcher/internal/core"
	"git.blender.org/blender-open-data/launcher/internal/rpc"
)

func TestBenchmarkScriptSelection(t *testing.T) {
	cache := t.TempDir()
	t.Setenv("LOCALAPPDATA", cache)
	previousLogger := core.DebugLogger
	core.DebugLogger = log.New(io.Discard, "", 0)
	t.Cleanup(func() { core.DebugLogger = previousLogger })
	script := rpc.BenchmarkScript{Checksum: "script-checksum"}
	cacheDirectory := filepath.Join(cache, "blender-benchmark-launcher", "benchmark-scripts", "script-checksum")
	cached := filepath.Join(cacheDirectory, "s", "main.py")
	custom := filepath.Join(cache, "rt1", "main.py")
	wrongName := filepath.Join(cache, "rt1", "other.py")
	directory := filepath.Join(cache, "directory", "main.py")
	for _, path := range []string{cached, custom, wrongName, filepath.Join(cacheDirectory, "valid.launcher")} {
		if err := os.MkdirAll(filepath.Dir(path), 0700); err != nil {
			t.Fatal(err)
		}
		if err := os.WriteFile(path, []byte("fixture only; never executed"), 0600); err != nil {
			t.Fatal(err)
		}
	}
	if err := os.MkdirAll(directory, 0700); err != nil {
		t.Fatal(err)
	}
	for _, test := range []struct {
		name, override, want string
		reject               bool
	}{
		{"override", custom, custom, false},
		{"default cache", "", cached, false},
		{"relative", "rt1/main.py", "", true},
		{"missing", filepath.Join(cache, "missing", "main.py"), "", true},
		{"directory", directory, "", true},
		{"other filename", wrongName, "", true},
	} {
		t.Run(test.name, func(t *testing.T) {
			got, err := resolveBenchmarkScript(script, test.override)
			if test.reject {
				if err == nil {
					t.Fatalf("invalid explicit script accepted: %v", got)
				}
				return
			}
			if err != nil || got == nil || string(*got) != test.want {
				t.Fatalf("got %v, %v; want %q", got, err, test.want)
			}
		})
	}
	if err := os.Remove(filepath.Join(cacheDirectory, "valid.launcher")); err != nil {
		t.Fatal(err)
	}
	if _, err := resolveBenchmarkScript(script, ""); err == nil {
		t.Fatal("default must still require a valid cache")
	}
	if got, err := resolveBenchmarkScript(script, custom); err != nil || got == nil || string(*got) != custom {
		t.Fatalf("explicit script should not require official script cache: %v, %v", got, err)
	}
}

func TestBenchmarkScriptFlagAndSubmit(t *testing.T) {
	previousLogger := core.DebugLogger
	core.DebugLogger = log.New(io.Discard, "", 0)
	transport := &rejectingTransport{}
	previousTransport := rpc.DefaultConfig.Client.Transport
	rpc.DefaultConfig.Client.Transport = transport
	t.Cleanup(func() {
		core.DebugLogger = previousLogger
		rpc.DefaultConfig.Client.Transport = previousTransport
		submitFlag = false
		_ = benchmarkCommand.Flags().Set("benchmark-script", "")
	})
	path := filepath.Join(t.TempDir(), "main.py")
	if err := benchmarkCommand.ParseFlags([]string{"--benchmark-script", path, "--submit"}); err != nil {
		t.Fatalf("explicit script option must parse: %v", err)
	}
	got, err := benchmarkCommand.Flags().GetString("benchmark-script")
	if err != nil || got != path {
		t.Fatalf("script path was lost: %q, %v", got, err)
	}
	if err := runBenchmarkCommand(benchmarkCommand, []string{"monster"}); err == nil || transport.calls != 0 {
		t.Fatalf("custom scripts must reject submit before metadata: %v, requests=%d", err, transport.calls)
	}
}
