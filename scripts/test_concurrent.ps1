param(
	[string] $Url = 'http://localhost:8080/api/orders/checkout',
	[int]	$ExpectedWinners = 3
)

$Tokens = @(
	'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJhdWQiOiJlY29tbWVyY2UtY2xpZW50cyIsImlzcyI6ImVjb21tZXJjZS1hcGkiLCJleHAiOjE3OTYxMzUxMTcsInN1YiI6ImFlNWUyMzk3LWNjYTUtNGM2NS04OWZhLTQzYzJhNDQzZTljOCIsImVtYWlsIjoiY3VzdG9tZXIxMzU2QGV4YW1wbGUuY29tIiwibmFtZSI6IkN1c3RvbWVyIDEzNTYiLCJqdGkiOiIxMDBjZTA2OC1mNWMwLTQ1MzEtYjZiZC1jMjhiYWMzNDIwMWUiLCJyb2xlIjoiQ3VzdG9tZXIiLCJpYXQiOjE3OTYxMzE1MTcsIm5iZiI6MTc5NjEzMTUxN30.catGHNJxc9KieO42QlBUqLzG7ATBv4L8sHkmzp6je9A'
	'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJhdWQiOiJlY29tbWVyY2UtY2xpZW50cyIsImlzcyI6ImVjb21tZXJjZS1hcGkiLCJleHAiOjE3OTYxMzUxMzcsInN1YiI6Ijk0NTFmMzgyLTU2MTItNDE5My05MDcwLWI0YzNlNzI3YzVmYyIsImVtYWlsIjoiY3VzdG9tZXIxMzU3QGV4YW1wbGUuY29tIiwibmFtZSI6IkN1c3RvbWVyIDEzNTciLCJqdGkiOiIzZTVmNTU3ZC03ZTg3LTQ0ZGEtYjJkMC0wMTdjMDRhMDhhY2YiLCJyb2xlIjoiQ3VzdG9tZXIiLCJpYXQiOjE3OTYxMzE1MzcsIm5iZiI6MTc5NjEzMTUzN30.VZ5NCNrXoL8_mzVv36N3hNRg1LgqsZPJO_XIPT2xiHM'
	'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJhdWQiOiJlY29tbWVyY2UtY2xpZW50cyIsImlzcyI6ImVjb21tZXJjZS1hcGkiLCJleHAiOjE3OTYxMzUxNjQsInN1YiI6IjhlNmMwZmZlLWI5NWQtNGE0YS04NzhjLTcwMTQ0ZTc2YjM4OCIsImVtYWlsIjoiY3VzdG9tZXIxMzU4QGV4YW1wbGUuY29tIiwibmFtZSI6IkN1c3RvbWVyIDEzNTgiLCJqdGkiOiJkOGRmODNiMi02ODQyLTQyODMtOGQ2ZC1mYzI2MWYxZDg3YmIiLCJyb2xlIjoiQ3VzdG9tZXIiLCJpYXQiOjE3OTYxMzE1NjQsIm5iZiI6MTc5NjEzMTU2NH0.CJ6763wvMVbT8jqiFRVV5oPvGDwq0uxS5pDBkzZ5rd4'
	'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJhdWQiOiJlY29tbWVyY2UtY2xpZW50cyIsImlzcyI6ImVjb21tZXJjZS1hcGkiLCJleHAiOjE3OTYxMzUxNzgsInN1YiI6ImU4MTUzMjM3LWZlYzctNGQ3Zi1hNDcxLTcwYzAwNzBiZWUyOCIsImVtYWlsIjoiY3VzdG9tZXIxMzU5QGV4YW1wbGUuY29tIiwibmFtZSI6IkN1c3RvbWVyIDEzNTkiLCJqdGkiOiI4NjU4ZDVjZS02MzlhLTQ2NjQtYmQxZS1iN2I3Mjg5NDM2ZTciLCJyb2xlIjoiQ3VzdG9tZXIiLCJpYXQiOjE3OTYxMzE1NzgsIm5iZiI6MTc5NjEzMTU3OH0.bvlZQKmuFp7TwnXa5lEWNgA1iRDLvs5thdQyVqQjHgM'
	'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJhdWQiOiJlY29tbWVyY2UtY2xpZW50cyIsImlzcyI6ImVjb21tZXJjZS1hcGkiLCJleHAiOjE3OTYxMzUxOTEsInN1YiI6ImE3N2UxNTQwLWIzMmItNDcyNy04MGQ1LTViMWI4OGZjMTQ4ZSIsImVtYWlsIjoiY3VzdG9tZXIxMzYwQGV4YW1wbGUuY29tIiwibmFtZSI6IkN1c3RvbWVyIDEzNjAiLCJqdGkiOiI5ZDk3MGY4OS0yODE0LTQ0ZDYtYTMzOC1iM2RhZDZkODk2OTciLCJyb2xlIjoiQ3VzdG9tZXIiLCJpYXQiOjE3OTYxMzE1OTEsIm5iZiI6MTc5NjEzMTU5MX0.jjPQZl-WgRU3bVdF-RVvxGfIq111vOe2XpL6gwslXrc'
)

if ($Tokens | Where-Object { $_ -like 'PASTE_*' }) { throw 'Paste all 5 tokens first.' }

Add-Type -AssemblyName System.Net.Http
$http = New-Object System.Net.Http.HttpClient
$http.Timeout = [TimeSpan]::FromSeconds(60)

$requests = foreach ($token in $Tokens) {
	$req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, $Url)
	$req.Headers.Authorization = New-Object System.Net.Http.Headers.AuthenticationHeaderValue('Bearer', $token)
	$req
}

Write-Host "`nSending $($Tokens.Count) concurrent checkouts to $Url ..." -ForegroundColor Cyan
$clock = [Diagnostics.Stopwatch]::StartNew()
$tasks = @($requests | ForEach-Object { $http.SendAsync($_) })
try { [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$tasks) } catch { }
$clock.Stop()

$results = for ($i = 0; $i -lt $tasks.Count; $i++) {
	if ($tasks[$i].IsFaulted) {
    	[pscustomobject]@{ User = $i + 1; Status = 'ERROR'; Success = $false
                       	Detail = $tasks[$i].Exception.GetBaseException().Message }
    	continue
	}
	$resp = $tasks[$i].Result
	$text = $resp.Content.ReadAsStringAsync().Result
	$detail = $text
	try {
    	$j = $text | ConvertFrom-Json
    	if ($j.detail) { $detail = $j.detail } elseif ($j.status) { $detail = $j.status }
	} catch { }
	if ($detail.Length -gt 90) { $detail = $detail.Substring(0, 90) + '...' }

	[pscustomobject]@{ User = $i + 1
                   	Status = "$([int]$resp.StatusCode) $($resp.StatusCode)"
                   	Success = $resp.IsSuccessStatusCode
                   	Detail = $detail }
}
$http.Dispose()

$results | Format-Table User, Status, Success, Detail -AutoSize -Wrap
$winners = @($results | Where-Object Success).Count
Write-Host ("Finished in {0} ms. Successful checkouts: {1} (expected {2})" -f $clock.ElapsedMilliseconds, $winners, $ExpectedWinners)

if ($winners -eq $ExpectedWinners) { Write-Host 'PASS: no overselling.' -ForegroundColor Green; exit 0 }
Write-Host 'FAIL: wrong number of successful checkouts.' -ForegroundColor Red; exit 1