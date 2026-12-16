$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Set-Location (Split-Path $PSScriptRoot -Parent)
$labels=@{}
foreach($s in Get-Content data/readings.tsv -Encoding utf8){
 $name,$label=$s.Split([char]9)
 $labels[$name]=$label
}
$zip=[IO.Compression.ZipFile]::OpenRead("$PWD/art/species.zip")
$out=[IO.StreamWriter]::new("$PWD/previews/species.html",$false,[Text.UTF8Encoding]::new($false))
try{
 $start,$end=(Get-Content tools/portfolio.html -Encoding utf8 -Raw) -split '%DATA%'
 $out.WriteLine($start)
 if($zip.Entries.Count -ne $labels.Count){throw 'count mismatch'}
 foreach($entry in $zip.Entries){
  $name=[IO.Path]::GetFileNameWithoutExtension($entry.Name).Replace('_',' ')
  if(!$labels.ContainsKey($name)){throw $name}
  $stream=$entry.Open()
  $buf=[IO.MemoryStream]::new()
  try{$stream.CopyTo($buf);$image=[Convert]::ToBase64String($buf.ToArray())}finally{$buf.Dispose();$stream.Dispose()}
  $out.WriteLine('["'+$name+'","'+$labels[$name]+'","'+$image+'"],')
 }
 $out.WriteLine($end)
}finally{$out.Dispose();$zip.Dispose()}
