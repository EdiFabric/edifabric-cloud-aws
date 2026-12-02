# ediFabric Native and ediFabric .NET API for AWS Lambda

## 1. Overview
This example hosts [ediFabric Native](https://www.edifabric.com/edifabric-native.html) behind an AWS Lambda and API Gateway HTTP API. It translates X12 EDI to JSON and back, validates transaction sets, and generates acknowledgments using the C# bindings from [edifabric-csharp-bindings](https://github.com/EdiFabric/edifabric-csharp-bindings).

The native library is a self-contained shared library. No `EdiFabric.Api` NuGet package, .NET EDI runtime, or JVM is required on the target machine beyond this Lambda host.

### Two projects
The solution has two APIs that you host yourself. Pick the one for your EDI, or run both:

| Project | Product | Standards | Operations |
| --- | --- | --- | --- |
| `EdiFabric.Api.AWS` | [ediFabric Native](https://www.edifabric.com/edifabric-native.html) | X12 and HIPAA | ediFabric Cloud v2 and v3 for X12 |
| `EdiFabric.Api.AWS.DotNet` | [ediFabric .NET](https://www.edifabric.com/edifabric-net.html) | X12, HIPAA, EDIFACT, EANCOM, HL7, NCPDP and VDA | The EdiNation InHouse API |

If you use **EdiNation InHouse** today, `EdiFabric.Api.AWS.DotNet` is its replacement: the same routes, query parameters and JSON, on the public EdiFabric NuGet package instead of `EdiFabric.Api`. For X12 and HIPAA you can also move to ediFabric Native. Sections 2 to 5 are about `EdiFabric.Api.AWS`, and [section 6](#6-edifabric-net-the-edination-inhouse-api) is about `EdiFabric.Api.AWS.DotNet`.

## 2. Requirements
- [Visual Studio](https://visualstudio.microsoft.com/vs/) or the .NET 10 SDK.
- An [AWS account](https://aws.amazon.com/) and the [AWS Toolkit for Visual Studio](https://aws.amazon.com/visualstudio/) or the [Amazon.Lambda.Tools](https://github.com/aws/aws-extensions-for-dotnet-cli) CLI.
- [Download Postman](https://www.postman.com/downloads/) - it's an application to consume/test your API.
- The native library for your platform:

| Platform | File |
| --- | --- |
| Windows (local) | `edifabric-x12-tools.dll` |
| Linux (AWS Lambda) | `edifabric-x12-tools.so` |
| macOS | `edifabric-x12-tools.dylib` |

[Download **ediFabric Native** 1.2.0 or later](https://www.edifabric.com/docs/edifabric-native/download.html)

Put the library in the repository root or in `EdiFabric.Api.AWS`, or set `Configuration.LibraryPath` / `EDIFABRIC_X12_LIB`. The project copies it next to the Lambda package on build when it is found in those folders. Deploy the Linux `.so` with the function.

- X12 test file(s). `samples/837p.txt` and the Postman collection in `samples` are ready to use. For more, use ours - [X12 HIPAA](https://support.edifabric.com/hc/en-us/sections/360001487352-X12-HIPAA-Files-Templates), [X12](https://support.edifabric.com/hc/en-us/sections/360005274077-X12-Files-Templates).

## 3. License
Set `Configuration.ApiKey` to your serial. Requests can also send their own serial in the `Ocp-Apim-Subscription-Key` header, as with ediFabric Cloud. The demo serial below works without an account, so you can try the API straight away. It has a small daily quota: when it's used up, the API answers 403 until the next day. For your own serial, [sign up free](https://www.edifabric.com/account.html) for the Community plan or [choose a plan](https://www.edifabric.com/pricing.html).

```
bd96a836feca45cb91c86ee65d281f52
```

The API licenses ediFabric Native with `ensure_token`, which keeps a token for each serial and refreshes it before it expires, so it needs ediFabric Native 1.2.0 or later. Serials without tokens, such as the demo serial and Community, are checked online on every operation.

ediFabric Native keeps one license and one model map per process, so `SerialGate` runs each request under its own serial and model map: requests for the same serial run in parallel, and a request for another serial waits for them, switches, and runs on its own. With `map/map.json`, its local models are used for every serial.

| Status | Meaning |
| --- | --- |
| 401 | The serial is missing or incorrect. |
| 403 | The daily quota is used up, or the plan doesn't cover this release or more machines. |
| 429 | Too many requests. |
| 503 | The license server can't be reached. |

### Before you expose the API
The API Gateway methods don't require an API key, so you can try them straight away. Before you share the URL, require an API key with a usage plan, or add an authorizer, so that only your callers can use your serial. The functions have only `AWSLambdaBasicExecutionRole`, which writes their logs. Add other permissions only if your changes need them.

## 4. Setup
Rebuild the solution. If there are any build errors, contact us at https://support.edifabric.com/hc/en-us/requests/new for assistance.

The C# bindings live in `EdiFabric.Api.AWS/Native` (`NativeMethods.cs` and `EdiFabricX12.cs`), based on the [edifabric-csharp-bindings](https://github.com/EdiFabric/edifabric-csharp-bindings) repository, with `ParseUtf8` and `BuildUtf8`, which work on UTF-8 bytes without converting to strings.

By default the API uses the online spec service (`SetMap` with `"default": "<serial>"`). To use local JSON models instead, place a `map/map.json` next to the Lambda project (see the bindings README for the map format).

## 5. Getting started
To deploy, follow the steps in the [How to use EDI API as AWS Lambda](https://support.edifabric.com/hc/en-us/articles/7726206553361-How-to-use-EDI-API-as-AWS-Lambda) article, then POST X12 EDI to:

| Endpoint | Native call |
| --- | --- |
| `POST /x12/read` | `EdiFabricX12.Parse` (JSON only) |
| `POST /x12/write` | `EdiFabricX12.Build` |
| `POST /x12/validate` | `EdiFabricX12.Parse` (JSON + validation report) |
| `POST /x12/ack` | `EdiFabricX12.Parse` (JSON + validation + 999/997/TA1) |
| `POST /x12/parse` | `EdiFabricX12.ParseUtf8` (JSON, + validation report in mode 2, + 999/997/TA1 in mode 3) |
| `POST /x12/build` | `EdiFabricX12.BuildUtf8` |

`read`, `write`, `validate` and `ack` are the [ediFabric Cloud v2](https://www.edifabric.com/docs/edifabric-cloud/x12-operations.html) X12 operations, and `parse` and `build` are the v3 ones. Send a serial in the `Ocp-Apim-Subscription-Key` header, or leave it out to use the configured one.

### ediFabric Cloud v3: parse and build

- **Parse:** send the X12 file with `Content-Type: application/octet-stream`, up to 5 MB. `mode` is `1` (JSON), `2` (JSON and the validation report) or `3` (also the acknowledgment), as the number or the name. `charSet` is the file's encoding, and `config` holds the validation and acknowledgment options as URL-escaped JSON, for example `{"validate":{"snip_level":4},"ack":{"gen997":true}}`. In modes 2 and 3 the response is two JSON documents back to back: split it at the byte offset in the `X-EdiFabric-Offset` header.
- **Build:** send the JSON with `Content-Type: application/json`, up to 50 MB, and optionally `postfix`, for example `%0D%0A` for a new line after each segment. The segments are written as they are, so include `SE`, `GE` and `IEA` with the correct counts.
- Another `Content-Type` returns 415, and a larger body returns 413. API Gateway accepts up to 10 MB and Lambda up to 6 MB, so those limits apply first. Unlike ediFabric Cloud, there is no `model` parameter: models come from `map/map.json` or the online spec library.

```bash
curl -X POST "https://<your-api-id>.execute-api.<region>.amazonaws.com/Prod/x12/parse?mode=3" -H "Content-Type: application/octet-stream" -D headers.txt -o response.bin --data-binary @claim.837
```

## 6. ediFabric .NET: the EdiNation InHouse API
`EdiFabric.Api.AWS.DotNet` hosts [ediFabric .NET](https://www.edifabric.com/edifabric-net.html) behind AWS Lambda, with the operations, query parameters and JSON of EdiNation InHouse and the hosted EdiNation API. It reads, writes, validates and acknowledges X12, HIPAA, EDIFACT, EANCOM, HL7, NCPDP Telecommunication and VDA, so a client of EdiNation InHouse changes only the URL.

### Requirements
- [Visual Studio](https://visualstudio.microsoft.com/vs/) or the .NET 10 SDK.
- Nothing else to download: the project references the [EdiFabric](https://www.nuget.org/packages/EdiFabric) NuGet package and the sample EDI templates (see [EDI templates](#edi-templates)).

### Endpoints
| Endpoint | Body | Response |
| --- | --- | --- |
| `POST /{standard}/read` | The EDI file, `application/octet-stream` | A JSON array of interchanges, each with its errors in `Result` |
| `POST /{standard}/write` | An interchange in JSON | The EDI file |
| `POST /{standard}/validate` | An interchange in JSON | An `OperationResult` |
| `POST /x12/ack`, `POST /edifact/ack` | An interchange in JSON | The 997, 999 and TA1, or the CONTRL, as a JSON array of interchanges |

`standard` is `x12` (also HIPAA), `edifact` (also EANCOM, EDIGAS and IATA), `hl7`, `ncpdp` (Telecommunication) or `vda`. The query parameters are EdiNation's, as in the [X12](https://www.edifabric.com/docs/edifabric-cloud/x12-operations.html), [EDIFACT](https://www.edifabric.com/docs/edifabric-cloud/edifact-operations.html), [HL7](https://www.edifabric.com/docs/edifabric-cloud/hl7-operations.html), [NCPDP](https://www.edifabric.com/docs/edifabric-cloud/ncpdp-operations.html) and [VDA](https://www.edifabric.com/docs/edifabric-cloud/vda-operations.html) operations:

| Operation | Query parameters |
| --- | --- |
| read | `charSet`, `continueOnError`, `ignoreNullValues`, `eancomS3`, `model` |
| write | `charSet`, `contentType`, `postfix`, `preserveWhitespace`, `eancomS3`, `sameRepetionAndDataElement`, `noG1`, `trailerMessage` |
| validate | `syntaxSet`, `basicSyntax`, `decimalPoint`, `skipTrailer`, `structureOnly`, `eancomS3` |
| ack | `ack` (`997` or `999`), `ackForValidTrans`, `batchAcks`, `technicalAck`, `detectDuplicates`, `tranRefNumber`, `interchangeRefNumber`, `ak901isP`, `syntaxSet`, `basicSyntax`, `eancomS3` |

Errors are answered as `{"Code": 400, "Details": ["..."]}`: 400 for the request, 401 for the serial, 403 for the plan or the daily quota, 503 when the license server can't be reached.

### Deploy it
One Lambda function, `EdiFunctions::HandleAsync`, serves every operation through the API Gateway route `/{standard}/{operation}` in `serverless.template`. It has 1024 MB of memory, because ediFabric .NET loads the templates when the function starts. Publish it as described for the Native project in [Getting started](#5-getting-started), selecting `EdiFabric.Api.AWS.DotNet`: `aws-lambda-tools-defaults.json` uses the stack `edinationtestnet`, so both projects can run side by side.

```bash
curl -X POST "{Your API URL}/x12/read" -H "Content-Type: application/octet-stream" --data-binary @samples/837p.txt
```

API Gateway passes request and response bodies as text. The EDI of `write` is returned in its `charSet`, so for encodings other than UTF-8 configure [binary media types](https://docs.aws.amazon.com/apigateway/latest/developerguide/api-gateway-payload-encodings.html) for the API.

### License
Set `ApiKey` in `Configuration.cs` to your serial. The demo serial works without an account, with a small daily quota. The API licenses the whole process with `License.EnsureToken` when it starts, so every request runs under that serial: unlike `EdiFabric.Api.AWS`, it doesn't read a serial from the `Ocp-Apim-Subscription-Key` header. Developer, Enterprise and Perpetual get a token that is cached on disk and refreshed before it expires. Community and the demo serial are checked online on each operation. On Enterprise and Perpetual hosts without internet access, call `EdiLicense.UseToken(token)` in the static constructor of `EdiFunctions` with your offline token. See [Licensing](https://www.edifabric.com/docs/edifabric-net/licensing.html).

### EDI templates
The transactions are the classes of the ediFabric .NET [EDI templates](https://www.edifabric.com/docs/edifabric-net/edi-templates.html). So that the API works straight away, the project references the `EdiFabric.Templates.*` NuGet packages, which have X12 004010, HIPAA 5010, EDIFACT D96A, D03B and D13B, EANCOM D01B, HL7 2.6, NCPDP Telecommunication D0 and VDA.

For other versions and for your trading partners, build class libraries from the C# templates of the [EDI spec library](https://www.edifabric.com/specs/index.html) or the [EDI Spec Builder](https://www.edifabric.com/spec-builder/index.html), and put the `.dll` files in the project's `templates` folder, or set `TemplatesPath` in `Configuration.cs` to another folder. The API loads them at startup, and `Edi/EdiTemplates.cs` picks the template for each transaction:

1. By the standard, the transaction ID and the version: `ST01` with `ST03` or `GS08`, `UNH`, `MSH-9` with `MSH-12`, or the NCPDP `G1`.
2. From the `templates` folder first, then ediFabric .NET itself (997, 999, TA1, CONTRL), then the template packages.
3. A template without a version in its `[Message]` attribute matches any version. Among those, the one whose namespace ends with the version wins, such as `X12004010` for 004010.
4. The `model` query parameter of read, or a `Model` property in a transaction's JSON, names the template assembly to use, when it's loaded. Read adds `Model` to every transaction, so JSON that comes back to write, validate or ack uses the same templates.

### Migrating from EdiNation InHouse
- Replace the `EdiFabric.Api` and `EdiFabric.dll` of EdiNation InHouse with this project. `EDINATION_AUTHAPI_URL` isn't used: the templates are in your deployment, not downloaded from EdiNation.
- The envelopes are the same: `X12Interchange`, `EdifactInterchange`, `Hl7Interchange`, `NcpdpTransmission` and `FlatMessage`, with `OperationResult` in `Result`. The transactions follow the classes of the templates, which use the same names as EdiNation's standard models, such as `BHT_BeginningOfHierarchicalTransaction`. For custom EdiNation models, download the C# of the same specs from the EDI Spec Builder and compare a read of your files before you switch.
- EdiNation model names in `model` or `Model`, such as `EdiNation.X12.HIPAA.005010`, aren't assemblies here, so they're ignored and the template is picked by the version.
- Write returns UTF-8 without a byte order mark by default, and recalculates the trailers (`SE`, `GE`, `IEA`, `UNT`, `UNZ`) and their counts.
- Not included: `analyze`, multipart uploads, and a serial per request.

### Before you expose the API
The API has no authentication, so you can try it locally. Before you expose it, add authentication, or put it behind an API gateway, so that only your callers can use your serial.

## 7. Warranty
*The source code in these example projects is strictly for demonstrational purposes and is provided "AS IS" without warranty of any kind, whether expressed or implied, including but not limited to the implied warranties of merchantability and/or fitness for a particular purpose.*

## 8. Additional information

[ediFabric .NET documentation](https://www.edifabric.com/docs/edifabric-net/introduction.html)

[ediFabric Native documentation](https://support.edifabric.com/hc/en-us/articles/37276016388125-Introduction)

[C# bindings](https://github.com/EdiFabric/edifabric-csharp-bindings)

[Support](https://support.edifabric.com/hc/en-us/requests/new)
### 2026 © EdiFabric
