# Offline editor regression only. Requires an already built x64 test assembly.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$TestAssembly,
    [Parameter(Mandatory=$true)][string]$VsTest,
    [string]$TestAdapterPath,
    [switch]$ImageOnly,
    [switch]$ImageCoreOnly,
    [switch]$ImageStandalone,
    [string]$ResultsDirectory = (Join-Path $PSScriptRoot 'offline-results')
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Resolve-ExistingFile([string]$Path, [string]$ExpectedName) {
    $item = Get-Item -LiteralPath $Path
    if ($item.PSIsContainer -or $item.Name -ine $ExpectedName) {
        throw "Expected file: $ExpectedName"
    }
    return $item.FullName
}

if (@($ImageOnly,$ImageCoreOnly,$ImageStandalone | Where-Object { $_ }).Count -gt 1) { throw 'Choose one image test mode.' }
$assemblyName = if ($ImageCoreOnly -or $ImageStandalone) { 'FireflyLite.OfflineImage.Core.Tests.dll' } else { 'FireflyLite.Tests.dll' }
$assembly = Resolve-ExistingFile $TestAssembly $assemblyName
$runner = Resolve-ExistingFile $VsTest 'vstest.console.exe'
$runDir = Join-Path $ResultsDirectory ([Guid]::NewGuid().ToString('N'))
$runDir = (New-Item -ItemType Directory -Path $runDir -Force).FullName

# Explicit allowlist: ordinary offline model, canvas and resource regression classes.
# Never run unfiltered test assemblies or launch the application.
$classes = @(
    'CanvasFoundationTests'
    'CanvasRenderingTests'
    'CanvasEditGestureTests'
    'ObjectCollectionTests'
    'ObjectHistoryTests'
    'ObjectVersionTests'
    'ObjectPlacementTests'
    'ImagePreviewServiceTests'
    'ImageAssetImporterTests'
    'OfflineImageResourceSetTests'
    'OfflineImagePackageTests'
    'OfflineImagePackageFileTests'
    'OfflineDocumentTests'
    'OfflineImageDocumentSessionTests'
    'OfflineImageLibraryTests'
    'OfflineImageThumbnailTests'
    'OfflineDocumentEditorTests'
    'OfflineDocumentEditorFormTests'
    'ProjectEditorIntegrationTests'
)
# Explicit method baseline for the standalone image module at this revision.
# Keep this list synchronized with source when adding image tests.
$imageMethods = @(
    'FireflyLite.Tests.ObjectProperties.OfflineImageResourceSetTests.CaptureDeduplicatesAndRetainsExactVersions'
    'FireflyLite.Tests.ObjectProperties.OfflineImageResourceSetTests.SnapshotSurvivesStoreDisposalAndRestoresIndependentBytes'
    'FireflyLite.Tests.ObjectProperties.OfflineImageResourceSetTests.MissingAndConflictingReferencesRejectWholeCapture'
    'FireflyLite.Tests.ObjectProperties.OfflineImageResourceSetTests.SameContentUsesStableOrderAndAllPersistedMetadata'
    'FireflyLite.Tests.ObjectProperties.OfflineImageResourceSetTests.EmptyDocumentAndInvalidIdentity'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageTests.RoundTripPreservesIdentityMetadataAndBytes'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageTests.TamperedContentAndUnknownVersionAreRejected'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageTests.TruncatedAndTrailingBytesAreRejected'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageTests.DuplicateResourceRecordAndInvalidDigestAreRejected'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageTests.InvalidCountAndResourceLengthAreRejected'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageTests.OversizedTitleRejectedBeforeAllocation'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageFileTests.NewSaveAndExplicitReplacement'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageFileTests.FailedEncodingLeavesOriginalAndRemovesTemporary'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageFileTests.LockedDestinationPreservesOriginalFileAndCleansTemporary'
    'FireflyLite.Tests.ObjectProperties.OfflineImagePackageFileTests.MissingDirectoryAndCorruptFileAreRejected'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.DocumentRoundTripPreservesNotesAndResources'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.CorruptEnvelopeAndUnexpectedTailAreRejected'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.NotesAndDeclaredPayloadAreBounded'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.FileSaveRequiresExplicitReplacementAndRoundTrips'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.DocumentSessionNewCloseAndIdentityGuards'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.DocumentSessionSaveRevertAndEquivalentContent'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.DocumentSessionFailedOpenPreservesDirtyDocumentAndPath'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.DocumentSessionCandidateSavePublishesOnlyAfterSuccess'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.DocumentSessionSaveAsAndExplicitOverwritePreserveOriginal'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.LegacyImagePackageImportRequiresSeparateSaveAndPreservesOriginal'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.FailedLegacyImportDoesNotDiscardCurrentDocument'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.ReloadAndRevertHaveDifferentDiskSemantics'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.ExternalChangeBlocksSaveUntilExplicitlyAllowed'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.MissingOrCorruptTrackedFileDoesNotGetSilentlyRecreated'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.EquivalentExternalRewriteDoesNotConflict'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.ValidOuterDigestDoesNotAcceptMalformedInnerFields'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.ChunkedNonSeekableStreamRoundTripsAndRejectsTruncation'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentTests.LockedDocumentSavePreservesDraftAndSavedBaseline'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorTests.TextDraftApplyAndDiscardAreSeparateFromSavedState'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorTests.InvalidDraftDoesNotPublishOrLoseInput'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorTests.ImageDraftAndTextSaveTogether'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorTests.FailedSaveAndOpenKeepDraftAndOriginalPath'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorTests.ExternalConflictPreservesDraftUntilExplicitReload'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorTests.DocumentCapacityRoundTripsAndRecordsMeasurements'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowStartsDisabledAndBindsTextDraft'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowSaveFailurePreservesFieldsAndSuccessResetsState'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowImportPreviewAndDiscardReleaseSelection'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowReusesFireflyThemeAndSharedControls'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.LibraryWindowReusesFireflyThemeAndSharedControls'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowShortcutsUseExistingActionsAndProtectTextKeys'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowReportsUtf8LimitWithoutDiscardingDraft'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowDisposeCanBeRepeated'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowLongFeedbackPreservesBoundedLayout'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowShowsOnlyCommittedFilePath'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowPreservesSelectionAcrossReloadOnlyForSameDocument'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowUnchangedTextRefreshPreservesSelection'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowFileCheckPreservesDraftAndSelectionOnExternalChange'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowImportSelectsExactResourceAndFailurePreservesPreview'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.WindowConfirmedRemovalSelectsNeighborAndRetainsOriginalFiles'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_ToolbarAndFeedbackAccessibility'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_FeedbackRegistrationAndWindowIsolation'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_EmptyDocumentAndImageSelection'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_FontMetricsAndResponsiveLayout'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_AccessibleRolesAndFeedbackOwnership'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_DocumentFailureMessagesStayConsistent'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_FileFailurePreservesEditorDisplay'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_ImageImportAndPreviewFeedbackStayDistinct'
    'FireflyLite.Tests.ObjectProperties.OfflineDocumentEditorFormTests.Presentation_FailedWindowsDetachAndDisposeIndependently'
    'FireflyLite.Tests.ObjectProperties.OfflineImageDocumentSessionTests.NewAndCloseRequireExplicitDiscard'
    'FireflyLite.Tests.ObjectProperties.OfflineImageDocumentSessionTests.SaveAsAndReplaceSnapshotTrackSavedState'
    'FireflyLite.Tests.ObjectProperties.OfflineImageDocumentSessionTests.FailedOpenAndSavePreserveState'
    'FireflyLite.Tests.ObjectProperties.OfflineImageDocumentSessionTests.EquivalentSnapshotAndRevertedContentAreClean'
    'FireflyLite.Tests.ObjectProperties.OfflineImageDocumentSessionTests.FileResultClassifiesExpectedFailuresWithoutChangingSession'
    'FireflyLite.Tests.ObjectProperties.OfflineImageDocumentSessionTests.FileResultRequiresExplicitOverwriteAndSupportsRepeatSave'
    'FireflyLite.Tests.ObjectProperties.OfflineImageDocumentSessionTests.RejectsSnapshotFromAnotherDocument'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.RenameAndRemovePreserveDocumentIdentityAndCleanState'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.ImportAndRemoveOrdinaryPngRoundTrip'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.BatchSkipsByteDuplicatesAndKeepsSuccessfulFiles'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.RemoveBatchAffectsOnlyExplicitReferencesAndRecountsBytes'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.OversizedBatchIsRejectedBeforeAnyImport'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.SteppedBatchCancellationPreservesSuccessfulItems'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.SteppedBatchStopsAfterExternalSnapshotChange'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.EmptyAndCancelledBeforeStartDoNotModifyDocument'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.SearchSortIsNumericStableAndDoesNotModifySavedSnapshot'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.LibraryWindowBlocksMutationDuringBatchAndRetainsTitleDraftOnCancel'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.SaveWithTitlePublishesCandidateOnlyAfterSuccessfulWrite'
    'FireflyLite.Tests.ObjectProperties.OfflineImageLibraryTests.RejectedImportDoesNotReplaceSnapshot'
    'FireflyLite.Tests.ObjectProperties.OfflineImageThumbnailTests.ThumbnailPreservesAspectAndOwnsIndependentBitmap'
    'FireflyLite.Tests.ObjectProperties.OfflineImageThumbnailTests.ThumbnailRejectsUnsupportedAndInvalidResources'
)
if ($ImageCoreOnly) {
    $classes = @(
        'OfflineImageResourceSetTests'
        'OfflineImagePackageTests'
        'OfflineImagePackageFileTests'
    'OfflineDocumentTests'
        'OfflineImageDocumentSessionTests'
    )
    $imageMethods = @($imageMethods | Where-Object {
        $className = ($_ -split '\.')[-2]
        $classes -contains $className
    })
    if ($imageMethods.Count -ne 40) { throw 'Core image method baseline mismatch.' }
    $filter = ($imageMethods | ForEach-Object { 'FullyQualifiedName=' + $_ }) -join '|'
} elseif ($ImageOnly -or $ImageStandalone) {
    $classes = @(
        'OfflineImageResourceSetTests'
        'OfflineImagePackageTests'
        'OfflineImagePackageFileTests'
    'OfflineDocumentTests'
        'OfflineImageDocumentSessionTests'
        'OfflineImageLibraryTests'
        'OfflineImageThumbnailTests'
    )
    $classes += @('OfflineDocumentEditorTests','OfflineDocumentEditorFormTests')
    # G20.4：保留原有 83 项基线，增加普通文档多窗口异常反馈及重复释放测试。
    if ($imageMethods.Count -ne 84) { throw 'Standalone image method baseline mismatch.' }
    $filter = ($imageMethods | ForEach-Object { 'FullyQualifiedName=' + $_ }) -join '|'
} else {
    $filter = ($classes | ForEach-Object {
        'FullyQualifiedName~FireflyLite.Tests.ObjectProperties.' + $_ + '.'
    }) -join '|'
}
$arguments = @(
    $assembly
    '/Platform:x64'
    "/TestCaseFilter:$filter"
    "/ResultsDirectory:$runDir"
    '/Logger:trx;LogFileName=offline.trx'
)
if ($TestAdapterPath) {
    $adapter = Get-Item -LiteralPath $TestAdapterPath
    if (-not $adapter.PSIsContainer) { throw 'TestAdapterPath must be a directory.' }
    $arguments += "/TestAdapterPath:$($adapter.FullName)"
}
& $runner @arguments
$exitCode = $LASTEXITCODE
$trx = Join-Path $runDir 'offline.trx'
if (-not (Test-Path -LiteralPath $trx -PathType Leaf)) {
    throw "No TRX generated; runner exit code: $exitCode"
}

[xml]$report = Get-Content -LiteralPath $trx -Raw
$counters = $report.SelectSingleNode("//*[local-name()='ResultSummary']/*[local-name()='Counters']")
if ($null -eq $counters) { throw 'TRX result counters missing.' }
$total = [int]$counters.GetAttribute('total')
$executed = [int]$counters.GetAttribute('executed')
$passed = [int]$counters.GetAttribute('passed')
$failed = [int]$counters.GetAttribute('failed')
Write-Host "TRX: $trx"
Write-Host "Total=$total Executed=$executed Passed=$passed Failed=$failed ExitCode=$exitCode"
# Check class discovery as well as aggregate success. An empty or incomplete
# discovery must never be accepted as a successful regression.
$methods = $report.SelectNodes("//*[local-name()='TestDefinitions']/*[local-name()='UnitTest']/*[local-name()='TestMethod']")
foreach ($class in $classes) {
    $expected = 'FireflyLite.Tests.ObjectProperties.' + $class
    $found = @($methods | Where-Object { $_.GetAttribute('className').Split(',')[0].Trim() -eq $expected })
    if ($found.Count -eq 0) { throw "No test discovered for $expected" }
}
if ($exitCode -ne 0 -or $total -le 0 -or $executed -ne $total -or $passed -ne $total -or $failed -ne 0) {
    throw 'Offline regression incomplete or failed; inspect TRX.'
}
# A class may still be present even when individual tests are missing.
# Join TRX test definitions to actual execution results by testId.
$definitions = @{}
foreach ($definition in $report.SelectNodes("//*[local-name()='TestDefinitions']/*[local-name()='UnitTest']")) {
    $method = $definition.SelectSingleNode("*[local-name()='TestMethod']")
    if ($null -eq $method) { continue }
    $id = $definition.GetAttribute('id')
    $className = $method.GetAttribute('className').Split(',')[0].Trim()
    $definitions[$id] = $className + '.' + $method.GetAttribute('name')
}
$expectedImages = @{}
foreach ($name in $imageMethods) { $expectedImages[$name] = 0 }
foreach ($result in $report.SelectNodes("//*[local-name()='Results']/*[local-name()='UnitTestResult']")) {
    $id = $result.GetAttribute('testId')
    if (-not $definitions.ContainsKey($id)) {
        throw "TRX result has no test definition: $id"
    }
    $name = $definitions[$id]
    if ($expectedImages.ContainsKey($name)) {
        if ($result.GetAttribute('outcome') -ne 'Passed') {
            throw "Image test did not pass: $name"
        }
        $expectedImages[$name]++
    } elseif ($ImageOnly -or $ImageCoreOnly -or $ImageStandalone) {
        throw "Unexpected test in image-only result: $name"
    }
}
foreach ($name in $imageMethods) {
    if ($expectedImages[$name] -ne 1) {
        throw "Expected exactly one passing result for $name; found $($expectedImages[$name])"
    }
}
if (($ImageOnly -or $ImageCoreOnly -or $ImageStandalone) -and $total -ne $imageMethods.Count) {
    throw "Image test total mismatch: expected $($imageMethods.Count), actual $total"
}
Write-Host "Verified image method baseline: $($imageMethods.Count)"
Write-Host 'Selected offline regression passed.'
