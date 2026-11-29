# HubLink

HubLink is a read-only Avalonia desktop client for branch shipment retrieval and CSV reporting. Requires the .NET 10 SDK.

~~~powershell
dotnet restore .\HubLink\HubLink.csproj
dotnet run --project .\HubLink\HubLink.csproj
~~~

Enter the instructor-provided full shipment request URL in the app, replacing the branch value or path segment with {branch}. Enter the branch ID separately and select Refresh. You can also set HUBLINK_REQUEST_URL and HUBLINK_BRANCH before launching. For a controlled scenario, enter the test URL with its mode parameter, then restore the normal URL afterward.

Extract the instructor Windows x64 ZIP outside the repository and run Start-HubLink.cmd before refreshing. The app defaults to the normal endpoint on port 5080 and BR-001. The response must identify the requested branch in its envelope and each shipment. For controlled tests use http://127.0.0.1:5080/api/test/shipments?branchCode={branch}&mode=delay or another documented mode. The HTTP timeout is five seconds. The [sample CSV](HubLink/sample-shipments.csv) is an InTransit export from BR-001.

The summary counts all rows from the last successful refresh. The filter only changes the visible list. Export CSV saves the filtered rows using UTC timestamps and quoted CSV fields where necessary.

See [verification](HubLink/VERIFICATION.md) for completed and pending checks.

Pair members: Phillip Jan Lemuel O. Pagasi-an II
AI assistance contributed to implementation and documentation.
