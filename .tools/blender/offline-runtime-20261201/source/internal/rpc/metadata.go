package rpc

import (
	"crypto/sha256"
	"encoding/json"
	"fmt"
	"io/ioutil"
	"os"
	"path/filepath"

	"git.blender.org/blender-open-data/launcher/internal/config"
	"git.blender.org/blender-open-data/launcher/internal/core"
)

const localMetadataSHA256 = "7c1d7e67a403c10b1ed50797e278e1edc496c24996638fde951557f9884789de"

func GetMetaData(_ Config) ([]Launcher, []BlenderVersion, error) {
	executable, err := os.Executable()
	if err != nil {
		return nil, nil, fmt.Errorf("locate local metadata: %w", err)
	}
	path := filepath.Join(filepath.Dir(executable), "metadata.json")
	core.DebugLogger.Printf("Reading local metadata: %s", path)

	body, err := ioutil.ReadFile(path)
	if err != nil {
		return nil, nil, fmt.Errorf("read local metadata %s: %w", path, err)
	}
	checksum := fmt.Sprintf("%x", sha256.Sum256(body))
	if checksum != localMetadataSHA256 {
		return nil, nil, fmt.Errorf("local metadata %s SHA256 mismatch: got %s, expected %s", path, checksum, localMetadataSHA256)
	}

	envelope := ResponseEnvelope{}
	err = json.Unmarshal(body, &envelope)
	if err != nil {
		return nil, nil, fmt.Errorf("parse local metadata %s: %w", path, err)
	}

	metadataResponse, ok := envelope.Message.(MetadataResponse)
	if !ok {
		return nil, nil, fmt.Errorf("local metadata %s: expected MetadataResponse found %T", path, envelope.Message)
	}

	core.DebugLogger.Print("Successfully read local metadata")

	return metadataResponse.Launchers, metadataResponse.BlenderVersions, nil
}

func GetLatestSupportedLauncher(launchers []Launcher) *Launcher {
	for _, launcher := range launchers {
		if launcher.CLI == config.CLI && launcher.Latest && launcher.OperatingSystem == core.CurrentOperatingSystem {
			return &launcher
		}
	}

	for _, launcher := range launchers {
		if launcher.Latest && launcher.OperatingSystem == core.CurrentOperatingSystem {
			return &launcher
		}
	}

	return nil
}

func GetCurrentLauncher(launchers []Launcher) (*Launcher, error) {
	core.DebugLogger.Print("Getting current launcher.")

	const baselineChecksum LauncherSHA256Checksum = "9d01636a9f9cf2386289bc4ab0cf1be9cd88b65097f0664066d519a197aee236"
	for _, launcher := range launchers {
		if launcher.Supported && launcher.CLI &&
			launcher.Label == LauncherLabel(config.Version) &&
			launcher.OperatingSystem == core.OperatingSystemWindows &&
			launcher.Checksum == baselineChecksum {
			checksum, err := GetLauncherChecksum()
			if err != nil {
				return nil, err
			}
			executable, err := os.Executable()
			if err != nil {
				return nil, err
			}
			info, err := os.Stat(executable)
			if err != nil {
				return nil, err
			}

			// The official entry permits the baseline, not official support for this fork.
			return &Launcher{
				Label:           LauncherLabel(config.LocalVersion),
				Checksum:        *checksum,
				Size:            SizeInBytes(info.Size()),
				OperatingSystem: core.CurrentOperatingSystem,
				CLI:             true,
			}, nil
		}
	}

	return nil, &CurrentLauncherNotSupportedError{NewLauncherURL: nil}
}

func FilterSupportedBlenderVersions(blenderVersions []BlenderVersion) []BlenderVersion {
	currentArchitecture := core.GetCurrentArchitecture()
	var supportedBlenderVersions []BlenderVersion = nil
	for _, blenderVersion := range blenderVersions {
		if blenderVersion.OperatingSystem == core.CurrentOperatingSystem &&
			blenderVersion.Architecture == currentArchitecture {
			supportedBlenderVersions = append(supportedBlenderVersions, blenderVersion)
		}
	}
	return supportedBlenderVersions
}
