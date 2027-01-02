import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import App from "./App.jsx";

beforeEach(() => {
  vi.stubGlobal("fetch", vi.fn(async () => ({
    ok: true,
    json: async () => [{ id: 1, title: "Write docs", priority: 5 }],
  })));
});

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

describe("App", () => {
  it("shows each task with its priority", async () => {
    render(<App />);
    expect(await screen.findByText("Write docs (priority 5)")).toBeTruthy();
  });

  it("sends the chosen priority", async () => {
    render(<App />);
    fireEvent.change(screen.getByPlaceholderText("New task"), { target: { value: "Ship" } });
    fireEvent.change(screen.getByLabelText("Priority"), { target: { value: "4" } });
    fireEvent.click(screen.getByRole("button", { name: "Add" }));
    await waitFor(() =>
      expect(fetch).toHaveBeenCalledWith(
        expect.stringContaining("/api/tasks"),
        expect.objectContaining({ method: "POST", body: JSON.stringify({ title: "Ship", priority: 4 }) }),
      ),
    );
  });

  it("disables Add until a title is typed", () => {
    render(<App />);
    expect(screen.getByRole("button", { name: "Add" }).disabled).toBe(true);
  });
});
