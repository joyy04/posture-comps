"""
Posture Coach: Phase 1 threshold analysis and usability statistics.

Reproduces the results reported in the paper:
  - Accuracy of the posture rules used in the Posture Coach (Table 2)
  - Cross-validated accuracy of the cutoff search, with and without calibration (Table 3)
  - Single angle vs. two-angle (OR) rule for slouching
  - System Usability Scale (SUS) scores and Wilcoxon signed-rank tests

Usage (from the repository root):
    python Analysis/posture_analysis.py

Requires Python 3 with pandas, numpy and scipy:
    pip install -r Analysis/requirements.txt   (tested with Python 3.13)

Results are printed and also saved as CSV files in Analysis/results/.
"""

import glob
import os

import numpy as np
import pandas as pd
from scipy.stats import wilcoxon

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PHASE1 = os.path.join(ROOT, "Data", "Phase1")
SURVEY = os.path.join(ROOT, "Data", "Survey")
RESULTS = os.path.join(ROOT, "Analysis", "results")

ANGLES = ["HeadHipAngle", "ShoulderSymmetry", "AnkleSymmetry", "HipAnkleAlignment",
          "HipThighAngle", "ThighSymmetry", "AnkleProximity", "ForwardLean", "SideLean",
          "PelvicTilt", "PelvicObliquity", "HipSideOffset", "ShoulderTilt", "BodySway",
          "AnkleProximityRatio"]
USED = ["ForwardLean", "PelvicTilt", "ShoulderTilt", "ThighSymmetry", "BodySway"]

# Postures counted as good posture in each mode. Comfortable/Normal is left out,
# since participants' natural posture cannot be labeled clearly good or poor.
GOOD = {"Sitting": ["StraightExtreme", "Reset"],
        "Standing": ["StraightExtreme", "StandingUpright", "Reset"]}

# Each posture problem: mode, poor-posture recordings, and the rule used in the Posture Coach
# (cutoffs match Assets/PostureCoach/CoachSettings.cs).
RULES = {
    "Sitting slouch": ("Sitting", ["SlouchedExtreme"],
                       lambda X: (X.ForwardLean > 4.5) | (X.PelvicTilt < -15)),
    "Sitting lean": ("Sitting", ["LeaningLeft", "LeaningRight"],
                     lambda X: X.ShoulderTilt.abs() > 2.4),
    "Legs crossed": ("Sitting", ["LegsCrossedLeft", "LegsCrossedRight"],
                     lambda X: X.ThighSymmetry > 5.1),
    "Standing slouch": ("Standing", ["SlouchedExtreme"],
                        lambda X: (X.ForwardLean > 3.0) | (X.PelvicTilt < -23)),
    "Weight shift": ("Standing", ["WeightShiftedLeft", "WeightShiftedRight"],
                     lambda X: X.BodySway.abs() > 2.7),
}
# Angle searched for each single-angle rule (absolute value for problems that can happen on either side)
SINGLE = {"Sitting lean": ("ShoulderTilt", True), "Legs crossed": ("ThighSymmetry", False),
          "Weight shift": ("BodySway", True)}
OR_RULES = ["Sitting slouch", "Standing slouch"]

FL_GRID = np.arange(0, 20.01, 0.5)   # forward lean cutoffs: 0 to 20 deg in 0.5 deg steps
PT_GRID = -np.arange(2, 60, 1)       # pelvic tilt cutoffs: -2 to -59 deg in 1 deg steps


# ---------------------------------------------------------------- loading and cleaning
def load_phase1():
    frames = []
    for path in sorted(glob.glob(os.path.join(PHASE1, "*", "*.csv"))):
        d = pd.read_csv(path, dtype={"ParticipantID": str})
        # Unity logged faster than the sensors update, so drop rows identical to the previous row
        repeat = d[ANGLES].fillna(-999).diff().abs().sum(axis=1) == 0
        repeat.iloc[0] = False
        d = d[~repeat].copy()
        d["trial"] = os.path.basename(path)
        d["P"] = int(d.ParticipantID.iloc[0])
        d["Cond"] = d.Condition.str.replace(r"[^A-Za-z]", "", regex=True)
        frames.append(d)
    D = pd.concat(frames, ignore_index=True)

    sizes = D.groupby("trial").size()
    frozen = sizes[sizes <= 10].index            # sensors stopped updating during these recordings
    p18 = D[(D.P == 18) & D.Cond.str.startswith("WeightShifted")].trial.unique()
    excluded = list(frozen) + list(p18)
    D = D[~D.trial.isin(excluded)]
    return D, excluded


def correct_to_neutral(D, calibrate=True):
    """Subtract each participant's average Reset (neutral) posture, separately for sitting and standing."""
    X = D.copy()
    if calibrate:
        neutral = X[X.Cond == "Reset"].groupby(["P", "Mode"])[USED].mean()
        idx = pd.MultiIndex.from_frame(X[["P", "Mode"]])
        X[USED] = X[USED].values - neutral.reindex(idx).values
    X["w"] = 1.0 / X.groupby("trial").trial.transform("size")   # each recording weighted equally
    return X


def rule_data(X, rule):
    mode, poor, _ = RULES[rule]
    X = X[(X.Mode == mode) & X.Cond.isin(poor + GOOD[mode])].copy()
    X["y"] = X.Cond.isin(poor)
    return X


# ---------------------------------------------------------------- balanced accuracy
def balanced_accuracy(flag, X):
    """Sensitivity and specificity with each recording weighted equally."""
    t = pd.DataFrame({"f": np.asarray(flag, float), "y": X.y.values, "t": X.trial.values})
    t = t.groupby("t").agg(f=("f", "mean"), y=("y", "first"))
    sens = t.f[t.y].mean()
    spec = 1 - t.f[~t.y].mean()
    return (sens + spec) / 2


def per_participant_ba(flag_fn, X):
    # nanmean: a participant with no recordings of a posture (P18 weight shift) is skipped
    return np.nanmean([balanced_accuracy(flag_fn(X[X.P == p]), X[X.P == p]) for p in sorted(X.P.unique())])


def _ba_matrix(F, X):
    y = X.y.values
    w = X.w.values
    sens = (F * (w * y)[:, None]).sum(0) / (w * y).sum()
    spec = 1 - (F * (w * ~y)[:, None]).sum(0) / (w * ~y).sum()
    return (sens + spec) / 2


def search_single(X, col, use_abs):
    """Try about 400 cutoffs across the range of the data; keep the one with the highest balanced accuracy."""
    v = X[col].abs() if use_abs else X[col]
    cuts = np.linspace(v.min(), v.max(), 400)
    ba = _ba_matrix(v.values[:, None] > cuts[None, :], X)
    return cuts[ba.argmax()]


def search_or(X):
    """Test every pair of forward lean and pelvic tilt cutoffs (grid search) using every third frame."""
    X = X.iloc[::3]
    fl = X.ForwardLean.values[:, None] > FL_GRID[None, :]
    best = (-1, None)
    for pt in PT_GRID:
        ba = _ba_matrix(fl | (X.PelvicTilt.values < pt)[:, None], X)
        i = ba.argmax()
        if ba[i] > best[0]:
            best = (ba[i], (FL_GRID[i], pt))
    return best[1]


def leave_one_participant_out(X, rule, use_or=True):
    """Choose the cutoff without one participant, test it on that participant, repeat for everyone."""
    scores = []
    for p in sorted(X.P.unique()):
        train, test = X[X.P != p], X[X.P == p]
        if rule in OR_RULES and use_or:
            fl, pt = search_or(train)
            flag = (test.ForwardLean > fl) | (test.PelvicTilt < pt)
        elif rule in OR_RULES:
            c = search_single(train, "ForwardLean", False)
            flag = test.ForwardLean > c
        else:
            col, a = SINGLE[rule]
            c = search_single(train, col, a)
            flag = (test[col].abs() if a else test[col]) > c
        scores.append(balanced_accuracy(flag, test))
    return np.nanmean(scores)


# ---------------------------------------------------------------- SUS
def sus_scores(df):
    odd = sum(df[f"SUS{i}"] - 1 for i in (1, 3, 5, 7, 9))
    even = sum(5 - df[f"SUS{i}"] for i in (2, 4, 6, 8, 10))
    return (odd + even) * 2.5


def usability():
    rows = []
    r2 = pd.read_csv(os.path.join(SURVEY, "round2_survey.csv"))
    r2["SUS"] = sus_scores(r2)
    print("\nSECOND ROUND USABILITY (n = %d)" % len(r2))
    print("  SUS mean %.1f (SD %.1f), median %.1f, range %.1f-%.1f" %
          (r2.SUS.mean(), r2.SUS.std(), r2.SUS.median(), r2.SUS.min(), r2.SUS.max()))
    print("  Recommend median %.1f (mean %.1f)" % (r2.Recommend.median(), r2.Recommend.mean()))
    p = wilcoxon(r2.SUS - 68).pvalue
    print("  Wilcoxon signed-rank vs. SUS average of 68: p = %.2f" % p)
    rows.append(("Second round SUS mean", round(r2.SUS.mean(), 1)))
    rows.append(("Wilcoxon vs 68 p", round(p, 2)))

    r1_path = os.path.join(SURVEY, "round1_survey.csv")
    if os.path.exists(r1_path):
        r1 = pd.read_csv(r1_path)
        r1["SUS"] = sus_scores(r1)
        print("\nFIRST ROUND USABILITY (n = %d completed the SUS)" % r1.SUS.notna().sum())
        print("  SUS mean %.1f (SD %.1f)" % (r1.SUS.mean(), r1.SUS.std()))
        if "Recommend" in r1:
            print("  Recommend median %.1f (n = %d)" % (r1.Recommend.median(), r1.Recommend.notna().sum()))
        m = r1[["Participant", "SUS"]].merge(r2[["Participant", "SUS"]], on="Participant",
                                              suffixes=("_1", "_2"))
        diff = m.SUS_2 - m.SUS_1
        p2 = wilcoxon(m.SUS_2, m.SUS_1).pvalue
        print("\nPAIRED COMPARISON (n = %d)" % len(m))
        print("  higher %d, same %d, lower %d; mean change %+.1f; Wilcoxon p = %.2f" %
              ((diff > 0).sum(), (diff == 0).sum(), (diff < 0).sum(), diff.mean(), p2))
        print("  first-round average of returning participants: %.1f" % m.SUS_1.mean())
        rows += [("First round SUS mean", round(r1.SUS.mean(), 1)), ("Paired p", round(p2, 2))]
    else:
        print("\n(First-round survey file not found: skipping first vs. second round comparison.)")
    return rows


# ---------------------------------------------------------------- main
def main():
    os.makedirs(RESULTS, exist_ok=True)
    D, excluded = load_phase1()
    print("Loaded %d frames from %d recordings (%d participants)." %
          (len(D), D.trial.nunique(), D.P.nunique()))
    print("Excluded recordings:", ", ".join(sorted(excluded)))

    Xc = correct_to_neutral(D, calibrate=True)
    Xr = correct_to_neutral(D, calibrate=False)

    table2, table3 = [], []
    for rule in RULES:
        Xrule = rule_data(Xc, rule)
        acc_all = per_participant_ba(RULES[rule][2], Xrule)
        cv_cal = leave_one_participant_out(Xrule, rule)
        cv_raw = leave_one_participant_out(rule_data(Xr, rule), rule)
        table2.append({"Rule": rule, "Accuracy of Posture Coach cutoffs (%)": round(acc_all * 100, 1),
                       "Cross-validated accuracy (%)": round(cv_cal * 100, 1)})
        table3.append({"Rule": rule, "Without calibration (%)": round(cv_raw * 100, 1),
                       "With calibration (%)": round(cv_cal * 100, 1)})

    t2, t3 = pd.DataFrame(table2), pd.DataFrame(table3)
    print("\nTABLE 2: POSTURE RULES")
    print(t2.to_string(index=False))
    print("\nTABLE 3: EFFECT OF CALIBRATION (cross-validated)")
    print(t3.to_string(index=False))
    t2.to_csv(os.path.join(RESULTS, "table2_rule_accuracy.csv"), index=False)
    t3.to_csv(os.path.join(RESULTS, "table3_calibration.csv"), index=False)

    print("\nSLOUCH: SINGLE ANGLE VS. OR RULE (cross-validated, calibrated)")
    rows = []
    for rule in OR_RULES:
        X = rule_data(Xc, rule)
        single = leave_one_participant_out(X, rule, use_or=False)
        both = leave_one_participant_out(X, rule, use_or=True)
        print("  %s: forward lean only %.1f%%, forward lean OR pelvic tilt %.1f%%" %
              (rule, single * 100, both * 100))
        rows.append({"Rule": rule, "Forward lean only (%)": round(single * 100, 1),
                     "OR rule (%)": round(both * 100, 1)})
    pd.DataFrame(rows).to_csv(os.path.join(RESULTS, "slouch_single_vs_or.csv"), index=False)

    pd.DataFrame(usability(), columns=["Measure", "Value"]).to_csv(
        os.path.join(RESULTS, "usability.csv"), index=False)


if __name__ == "__main__":
    main()
