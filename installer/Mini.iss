[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
  Args: String;
begin
  Result := '';
  try
    ExtractTemporaryFile('Hannah.exe');
    ExtractTemporaryFile('Ensure-Dependencies.ps1');
    WizardForm.PreparingLabel.Caption :=
      'Checking .NET Desktop and Windows OCR. Missing components will be installed. This can take several minutes.';
    Args := '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' +
      ExpandConstant('{tmp}\Ensure-Dependencies.ps1') + '"';
    if not Exec(ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe'),
        Args, ExpandConstant('{tmp}'), SW_HIDE, ewWaitUntilTerminated, Code) then
    begin
      Result := 'Windows PowerShell could not start. Check Windows policy and retry.';
      exit;
    end;
    Log(Format('Hannah prerequisite check returned %d', [Code]));
    case Code of
      0: Result := '';
      30: begin
        NeedsRestart := True;
        Result := 'Windows needs a restart. Restart Windows and run Setup Mini again.';
      end;
      31: Result := 'The Microsoft download failed three times. Check your network or use the offline Setup.';
      32: Result := 'Microsoft signature verification failed. No downloaded installer was run. Check your clock and network.';
      33: Result := 'The .NET installer failed. Finish pending updates and retry, or use offline Setup.';
      34: Result := 'Windows could not add English OCR. Check Windows Update access and language policy, then retry.';
      36: Result := 'The runtime installer is still running. Wait for it to finish before retrying.';
      21, 35: Result := 'Hannah could not initialize. Check Windows OCR and the x64 .NET 10 Desktop runtime, then retry.';
    else
      Result := Format('Unable to verify prerequisites (code %d). Check Windows policy and retry.', [Code]);
    end;
  except
    Result := GetExceptionMessage;
  end;
end;
