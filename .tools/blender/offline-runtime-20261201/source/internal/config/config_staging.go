//go:build staging
// +build staging

package config

var Version = "0.0.0-staging"
var SentryDSN = ""

const Debug = true

const opendataHomeURL = "https://opendata.staging.blender.org/"
const aboutURL = "https://opendata.staging.blender.org/about/"
const accountBenchmarksURL = "https://opendata.staging.blender.org/users/benchmarks/"
const metadataURL = "https://opendata.staging.blender.org/benchmarks/metadata/"
const submitURL = "https://opendata.staging.blender.org/benchmarks/submit/"
const authenticationURL = "wss://opendata.staging.blender.org/launcher_authenticator/"
const logsURL = "https://opendata.staging.blender.org/benchmarks/logs/"
