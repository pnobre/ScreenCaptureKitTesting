namespace PNobre.Screencapturekit

open System
open Foundation
open ScreenCaptureKit
open AVFoundation

module Program =
    let runCapture () = async {
        let! content = SCShareableContent.GetShareableContentAsync() |> Async.AwaitTask
        let maybeDisplay = Array.tryHead content.Displays
        match maybeDisplay with
        | None ->
            printfn "No displays found."
        | Some display ->
            use filter = new SCContentFilter(display, Array.empty<SCWindow>, SCContentFilterOption.Exclude)
            let config = new SCStreamConfiguration(Width = unativeint 1920,
                                                   Height = unativeint 1080,
                                                   MinimumFrameInterval = CoreMedia.CMTime.FromSeconds(1, 60),
                                                   QueueDepth = 5)
            let outputUrl = NSUrl.FromFilename("/Users/pnobre/screencapture.mp4")
            let recordingConfig  = new SCRecordingOutputConfiguration(OutputUrl = outputUrl,
                                                                      VideoCodecType = AVVideoCodecType.Hevc)
            
            let streamDelegate = 
                { new SCStreamDelegate() with
                    override _.DidStop(stream, error) =
                        printfn $"Stream stopped with error: %A{error}" }

            let recordingDelegate = 
                { new SCRecordingOutputDelegate() with
                    override _.DidStartRecording(recordingOutput) =
                        printfn "Recording started"
                    override _.DidFinishRecording(recordingOutput) =
                        printfn "Recording finished"
                    override _.DidFail(recordingOutput, error) =
                        printfn $"Recording failed with error: %A{error}" }

            use stream = new SCStream(filter, config, streamDelegate)
            use recordingOutput = new SCRecordingOutput(recordingConfig, recordingDelegate)
            match stream.AddRecordingOutput recordingOutput with
            | true, _ ->
                Console.WriteLine "Recording started. Press Enter to stop."
                stream.StartCapture(fun _ -> ())
                Console.ReadLine () |> ignore
                stream.StopCapture(fun _ -> ())
                Console.WriteLine $"Recording saved to %s{outputUrl.Path}"
            | false, error ->
                printfn $"Failed to add recording output: %A{error}"
    }
    [<EntryPoint>]
    let main argv =
        runCapture ()
        |> Async.RunSynchronously
        0 // return an integer exit code