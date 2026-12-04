package io.github.qa.foundry.application.traffic.port;

import io.github.qa.foundry.domain.traffic.Recording;
import java.io.InputStream;

/**
 * Reads the calls a browser recorded in a HAR file (Anti-Corruption Layer over
 * HAR 1.2, E2.17): each entry an exchange of the same model as a span gives,
 * nothing of the format's own types. Refuses what is not a HAR with
 * {@link RecordingNotReadable}, one holding more entries than it reads with
 * {@link RecordingTooLarge}.
 */
public interface RecordingReader {
   /** The recording this stream holds, read as it comes: the caller bounds it. */
   Recording recording(InputStream file);
}
