package cli

import (
	"errors"
	"io"
	"log"
	"net/http"
	"os"
	"path/filepath"
	"testing"

	"git.blender.org/blender-open-data/launcher/internal/core"
	"git.blender.org/blender-open-data/launcher/internal/rpc"
)

func TestBenchmarkAcceptsExplicitExecutable(t *testing.T) {
	err := benchmarkCommand.ParseFlags([]string{"--blender-executable", "fixture-blender.exe"})
	if err != nil {
		t.Fatalf("explicit Blender path option was rejected: %v", err)
	}
	value, err := benchmarkCommand.Flags().GetString("blender-executable")
	if err != nil || value != "fixture-blender.exe" {
		t.Fatalf("explicit path was not retained: %q, %v", value, err)
	}
	t.Cleanup(func() { _ = benchmarkCommand.Flags().Set("blender-executable", "") })
}

func TestBenchmarkExecutableSelection(t *testing.T) {
	cache := t.TempDir()
	t.Setenv("LOCALAPPDATA", cache)
	previousLogger := core.DebugLogger
	core.DebugLogger = log.New(io.Discard, "", 0)
	t.Cleanup(func() { core.DebugLogger = previousLogger })
	version := rpc.BlenderVersion{Checksum: "12345678abcdef"}
	versionDirectory := filepath.Join(cache, "blender-benchmark-launcher", "blender-versions", "12345678")
	cached := filepath.Join(versionDirectory, "original", "blender.exe")
	short := filepath.Join(cache, "b52", "blender.exe")
	for _, path := range []string{cached, short, filepath.Join(versionDirectory, "valid.launcher")} {
		if err := os.MkdirAll(filepath.Dir(path), 0700); err != nil {
			t.Fatal(err)
		}
		if err := os.WriteFile(path, []byte("fixture only; never executed"), 0600); err != nil {
			t.Fatal(err)
		}
	}
	for _, test := range []struct {
		name, override, want string
		reject               bool
	}{
		{"explicit short path", short, short, false},
		{"default cache", "", cached, false},
		{"relative", "relative/blender.exe", "", true},
		{"missing", filepath.Join(cache, "missing.exe"), "", true},
		{"directory", cache, "", true},
	} {
		t.Run(test.name, func(t *testing.T) {
			got, err := resolveBenchmarkExecutable(version, test.override)
			if test.reject {
				if err == nil {
					t.Fatalf("unsafe/missing explicit path accepted: %v", got)
				}
				return
			}
			if err != nil || got == nil || string(*got) != test.want {
				t.Fatalf("got %v, %v; want %q", got, err, test.want)
			}
		})
	}
}

type rejectingTransport struct{ calls int }

func (transport *rejectingTransport) RoundTrip(*http.Request) (*http.Response, error) {
	transport.calls++
	return nil, errors.New("test prevents network access")
}

func TestBenchmarkRefusesLocalSubmitBeforeMetadata(t *testing.T) {
	previousLogger := core.DebugLogger
	core.DebugLogger = log.New(io.Discard, "", 0)
	t.Cleanup(func() { core.DebugLogger = previousLogger })
	transport := &rejectingTransport{}
	previous := rpc.DefaultConfig.Client.Transport
	rpc.DefaultConfig.Client.Transport = transport
	submitFlag = true
	t.Cleanup(func() { submitFlag = false; rpc.DefaultConfig.Client.Transport = previous })
	err := runBenchmarkCommand(benchmarkCommand, []string{"monster"})
	if err == nil || transport.calls != 0 {
		t.Fatalf("local submission must fail before metadata: err=%v, requests=%d", err, transport.calls)
	}
}
