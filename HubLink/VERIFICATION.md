# HubLink verification checklist

The .NET 10 project built successfully. The production ViewModel and exporter were exercised through a temporary console harness against the instructor-provided Windows API. This did not exercise Avalonia window interactions or the save dialog.

| Scenario | Observed result |
|---|---|
| AC-01 | Live BR-001 returned five shipments. Branch and shipment fields were validated by the application. |
| AC-02 | Pending 1, InTransit 2, Delivered 1, Exception 1, All 5. |
| AC-03 | Summary remained 5 total with counts 1, 2, 1, 1 while filtering. |
| AC-04 | Delayed request set loading and disabled the refresh command while pending. Visual responsiveness remains unverified. |
| AC-05 | HTTP 400, HTTP 500, timeout, unreachable address, stale-data feedback and retry checks passed. |
| AC-06 | BR-999 returned an empty result, and invalid JSON gave an unusable-data message. |
| AC-07 | The application exporter produced sample-shipments.csv from the two live InTransit rows. Header, field order, comma/quote escaping and UTC timestamps were also checked with a synthetic row. |
| AC-08 | Export failure feedback is implemented. Save dialog and unwritable destination checks remain open. |

During the first live run, HTTP 400 escaped the refresh handler. The catch filter now handles InvalidDataException explicitly. The complete harness passed on the rerun.
