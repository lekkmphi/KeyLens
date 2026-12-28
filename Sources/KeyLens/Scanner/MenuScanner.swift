import Foundation
import Carbon

final class MenuScanner {
    private let queue: OperationQueue = {
        let queue = OperationQueue()
        queue.name = "KeyLens.menu"
        queue.maxConcurrentOperationCount = 1
        queue.qualityOfService = .userInitiated
        return queue
    }()
    // These properties stay on the main thread. AX elements never leave memory.
    private var cache: [String: (snapshot: MenuSnapshot, time: TimeInterval)] = [:]
    private var request: BlockOperation?

    func cancel() {
        request?.cancel()
        request = nil
    }

    func scan(_ target: AppTarget, refresh: Bool = false,
              completion: @escaping (Result<MenuSnapshot, ScanError>) -> Void) {
        cancel()
        guard !IsSecureEventInputEnabled() else { completion(.failure(.secureInput)); return }
        guard AXIsProcessTrusted() else { cache.removeAll(); completion(.failure(.permission)); return }
        let now = ProcessInfo.processInfo.systemUptime
        cache = cache.filter { now - $0.value.time < 12 }
        if !refresh, let match = cache[target.bundleID], match.snapshot.target == target {
            completion(.success(match.snapshot))
            return
        }
        let job = BlockOperation()
        request = job
        job.addExecutionBlock { [weak self, weak job] in
            guard let job, !job.isCancelled else { return }
            let outcome: Result<MenuSnapshot, ScanError>
            do { outcome = .success(try MenuReader(target: target, operation: job).read()) }
            catch { outcome = .failure(error as? ScanError ?? .unavailable) }
            DispatchQueue.main.async {
                guard let self, self.request === job, !job.isCancelled else { return }
                self.request = nil
                guard !IsSecureEventInputEnabled() else { completion(.failure(.secureInput)); return }
                if case .success(let snapshot) = outcome {
                    if self.cache.count >= 6, let oldest = self.cache.min(by: { $0.value.time < $1.value.time }) {
                        self.cache[oldest.key] = nil
                    }
                    self.cache[target.bundleID] = (snapshot, ProcessInfo.processInfo.systemUptime)
                }
                completion(outcome)
            }
        }
        queue.addOperation(job)
    }

    func perform(_ action: MenuAction, in target: AppTarget, completion: @escaping (Bool) -> Void) {
        cache[target.bundleID] = nil
        queue.addOperation {
            let success = action.press(in: target)
            DispatchQueue.main.async { completion(success) }
        }
    }
}
