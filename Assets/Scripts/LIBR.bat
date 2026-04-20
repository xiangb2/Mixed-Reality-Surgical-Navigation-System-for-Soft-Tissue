@echo off
setlocal enabledelayedexpansion

set "INTRAOP_FOLDER=D:\Data\LiverIGT\ptdata\Pt_10122022\IntraOperative\HoloData"
set "PREOP_FOLDER=D:\Data\LiverIGT\ptdata\Pt_10122022\PreOperative"
set "BUILD_DIR=C:\BMLToolkit-9.0-build1\bin\Debug"
set "CY=10122022"

echo Running LIBR_ICP...
C:\BMLToolkit-9.0-build\bin\debug\LIBR_GeneralWeightedPatchICP.exe ^
    %INTRAOP_FOLDER% ^
    %PREOP_FOLDER%\1012_InputLiverForSPMESH.vtk ^
    %INTRAOP_FOLDER%\10122022_AnteriorSurface.vtk ^
    3 ^
    %PREOP_FOLDER%\FalciformPatch.vtk ^
    %INTRAOP_FOLDER%\10122022_Falciform.vtk ^
    %PREOP_FOLDER%\LeftInferiorRidgePatch.vtk ^
    %INTRAOP_FOLDER%\10122022_LeftInferiorRidge.vtk ^
    %PREOP_FOLDER%\RightInferiorRidgePatch.vtk ^
    %INTRAOP_FOLDER%\10122022_RightInferiorRidge.vtk ^
    0

echo Creating LIBR.cfg...
(
echo OUTPUT_DIR: %INTRAOP_FOLDER%
echo CASE_PREFIX: %CY%
echo MESH_FILES: %PREOP_FOLDER%\1012_mesh.vtk %PREOP_FOLDER%\1012_bel.vtk %PREOP_FOLDER%\1012_GlobalBdryNodeIds.out
echo LIBR_MODE_FILES: %PREOP_FOLDER%\1012_ControlPoints.out %PREOP_FOLDER%\1012_LIBR_Displacement.bin %PREOP_FOLDER%\1012_LIBR_Stress.bin %PREOP_FOLDER%\1012_LIBR_Strain.bin %PREOP_FOLDER%\1012_LIBR_StressStrain.bin 1e-8
echo CORRESPONDENCE: 1 1.0 0.001 0.001 %INTRAOP_FOLDER%\%CY%_AnteriorSurface_wICPRegistered.vtk %PREOP_FOLDER%\1012_AllAnteriorSurfaceNodeIds.out
echo CORRESPONDENCE: 1 1.0 0.001 0.001 %INTRAOP_FOLDER%\%CY%_Falciform_wICPRegistered.vtk %PREOP_FOLDER%\1012_AllAnteriorSurfaceNodeIds.out
echo CORRESPONDENCE: 1 0.3 0.001 0.001 %INTRAOP_FOLDER%\%CY%_Falciform_wICPRegistered.vtk %PREOP_FOLDER%\1012_FalciformSurfaceNodeIds.out
echo CORRESPONDENCE: 1 1.0 0.001 0.001 %INTRAOP_FOLDER%\%CY%_LeftInferiorRidge_wICPRegistered.vtk %PREOP_FOLDER%\1012_AllAnteriorSurfaceNodeIds.out
echo CORRESPONDENCE: 1 0.3 0.001 0.001 %INTRAOP_FOLDER%\%CY%_LeftInferiorRidge_wICPRegistered.vtk %PREOP_FOLDER%\1012_LeftInferiorRidgeSurfaceNodeIds.out
echo CORRESPONDENCE: 1 1.0 0.001 0.001 %INTRAOP_FOLDER%\%CY%_RightInferiorRidge_wICPRegistered.vtk %PREOP_FOLDER%\1012_AllAnteriorSurfaceNodeIds.out
echo CORRESPONDENCE: 1 0.3 0.001 0.001 %INTRAOP_FOLDER%\%CY%_RightInferiorRidge_wICPRegistered.vtk %PREOP_FOLDER%\1012_RightInferiorRidgeSurfaceNodeIds.out
echo CORRESPONDENCE: 1 1.0 0.001 0.001 %INTRAOP_FOLDER%\%CY%_Posterior_wICPRegistered.vtk %PREOP_FOLDER%\1012_PosteriorSurfaceNodeIds.out
) > %INTRAOP_FOLDER%\LIBR.cfg

echo Running LIBR_NonrigidCXX_LIBR_LIVR_scaling_Tikhonov...
powershell "%BUILD_DIR%\LIBR_NonrigidCXX_LIBR_LIVR_scaling_Tikhonov.exe %INTRAOP_FOLDER%\LIBR.cfg | Tee-Object -FilePath %INTRAOP_FOLDER%\1012_NonrigidRegister.out"

echo Running LIBR_DeformIntraOpTarget2...
%BUILD_DIR%\LIBR_DeformIntraOpTarget2.exe ^
    %PREOP_FOLDER%\1012_mesh.vtk ^
    %INTRAOP_FOLDER%\1012_mesh_Deformed.vtk ^
    %INTRAOP_FOLDER%\%CY%_displacement.out ^
    %BUILD_DIR%\LIBR_liver.prop ^
    0 ^
    %PREOP_FOLDER%\1012_subsrf_Portal.vtk ^
    %INTRAOP_FOLDER%\1012_subsrf_Portal_Deformed.obj ^
    %PREOP_FOLDER%\1012_subsrf_Hepatic.vtk ^
    %INTRAOP_FOLDER%\1012_subsrf_Hepatic_Deformed.obj ^
    %PREOP_FOLDER%\1012_Tumor.ply ^
    %INTRAOP_FOLDER%\1012_Tumor_Deformed.obj ^
    %PREOP_FOLDER%\1012_ResectionPlane.ply ^
    %INTRAOP_FOLDER%\1012_ResectionPlane_Deformed.obj ^
    %PREOP_FOLDER%\1012_PosteriorSurfaceNodeIds.vtk ^
    %INTRAOP_FOLDER%\1012_PosteriorSurfaceNodeIds_Deformed.obj

echo Copying output files...
powershell "Copy-Item -Path %INTRAOP_FOLDER%\*.* -Destination %INTRAOP_FOLDER%\%CY%"

echo Process completed.
