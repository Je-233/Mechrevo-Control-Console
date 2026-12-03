package rpc

import (
	"errors"
	"io"
	"log"
	"net/http"
	"testing"

	"git.blender.org/blender-open-data/launcher/internal/core"
)

type blockedSubmissionTransport struct{ calls int }

func (transport *blockedSubmissionTransport) RoundTrip(*http.Request) (*http.Response, error) {
	transport.calls++
	return nil, errors.New("test blocks network")
}

func TestLocalSubmissionNeverSendsRequest(t *testing.T) {
	previousLogger := core.DebugLogger
	core.DebugLogger = log.New(io.Discard, "", 0)
	t.Cleanup(func() { core.DebugLogger = previousLogger })
	transport := &blockedSubmissionTransport{}
	requestConfig := DefaultConfig
	requestConfig.Client.Transport = transport
	_, err := PostBenchmarkResults(requestConfig, "", Launcher{Label: "3.3.0+b52.1", Supported: false}, nil)
	if err == nil || transport.calls != 0 {
		t.Fatalf("unsupported local launcher submission must stop before network: err=%v requests=%d", err, transport.calls)
	}
}
