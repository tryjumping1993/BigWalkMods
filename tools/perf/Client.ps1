function Invoke-BwmCompanion([string]$q, [int]$timeout = 60) {
    (Invoke-WebRequest -Uri ("http://127.0.0.1:17361/" + $q) -UseBasicParsing -TimeoutSec $timeout).Content
}
