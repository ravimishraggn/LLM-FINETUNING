#!/usr/bin/env python3
"""
LoRA / QLoRA fine-tuning script.

Mock mode  (--mock):  simulates the full pipeline in ~20s — no GPU needed.
Real mode  (default): requires Python packages + GPU.
  pip install unsloth transformers peft datasets torch

Progress is printed as  PROGRESS:<0-100>  lines so the C# orchestrator
can parse and store them in the database.
"""

import argparse, json, os, sys, time

def log(msg): print(msg, flush=True)
def progress(pct): log(f"PROGRESS:{pct}")


# ── Argument parsing ─────────────────────────────────────────────────────────
parser = argparse.ArgumentParser()
parser.add_argument("--dataset",      required=True)
parser.add_argument("--base-model",   required=True)
parser.add_argument("--output-name",  required=True)
parser.add_argument("--epochs",       type=int,   default=3)
parser.add_argument("--lora-rank",    type=int,   default=16)
parser.add_argument("--lora-alpha",   type=float, default=32)
parser.add_argument("--output-dir",   default="/data")
parser.add_argument("--technique",    default="QLoRA", choices=["LoRA","QLoRA"])
parser.add_argument("--mock",         action="store_true")
args = parser.parse_args()


# ── Load dataset ─────────────────────────────────────────────────────────────
log(f"Loading dataset: {args.dataset}")
with open(args.dataset) as f:
    examples = json.load(f)
log(f"  {len(examples)} training examples found")
progress(12)


# ── MOCK MODE ────────────────────────────────────────────────────────────────
if args.mock:
    log("=== MOCK MODE: simulating training (no GPU required) ===")
    log(f"  Technique : {args.technique}")
    log(f"  Base model: {args.base_model}")
    log(f"  LoRA rank : {args.lora_rank}  alpha: {args.lora_alpha}")
    log(f"  Epochs    : {args.epochs}")

    total_steps = args.epochs * max(len(examples), 1)
    for step in range(1, total_steps + 1):
        time.sleep(0.4)          # simulate work
        pct = 12 + int(76 * step / total_steps)
        loss = round(2.1 - 1.6 * (step / total_steps), 4)
        log(f"  step {step}/{total_steps}  loss={loss}")
        progress(pct)

    log("Training complete (mock). Adapter saved to: (mocked path)")
    progress(90)
    sys.exit(0)


# ── REAL MODE (GPU + Python packages required) ────────────────────────────────
try:
    log("Loading model with QLoRA (4-bit quantisation)...")
    from unsloth import FastLanguageModel
    import torch
    from datasets import Dataset
    from trl import SFTTrainer
    from transformers import TrainingArguments

    max_seq_length = 512
    model, tokenizer = FastLanguageModel.from_pretrained(
        model_name     = args.base_model,
        max_seq_length = max_seq_length,
        dtype          = None,           # auto-detect
        load_in_4bit   = (args.technique == "QLoRA"),
    )
    progress(25)

    log(f"Applying LoRA (rank={args.lora_rank}, alpha={args.lora_alpha})...")
    model = FastLanguageModel.get_peft_model(
        model,
        r              = args.lora_rank,
        lora_alpha     = args.lora_alpha,
        target_modules = ["q_proj","k_proj","v_proj","o_proj",
                          "gate_proj","up_proj","down_proj"],
        lora_dropout   = 0.05,
        bias           = "none",
        use_gradient_checkpointing = "unsloth",
    )
    progress(35)

    # format: Alpaca-style prompt
    def format_example(ex):
        return (
            "### Instruction:\n"
            f"{ex['input']}\n\n"
            "### Response:\n"
            f"{ex['output']}"
        )

    hf_data = Dataset.from_list([{"text": format_example(e)} for e in examples])
    progress(40)

    output_dir = os.path.join(args.output_dir, f"adapter_{args.output_name}")
    trainer = SFTTrainer(
        model      = model,
        tokenizer  = tokenizer,
        train_dataset = hf_data,
        dataset_text_field = "text",
        max_seq_length     = max_seq_length,
        args = TrainingArguments(
            per_device_train_batch_size = 2,
            gradient_accumulation_steps = 4,
            num_train_epochs  = args.epochs,
            learning_rate     = 2e-4,
            fp16              = not torch.cuda.is_bf16_supported(),
            bf16              = torch.cuda.is_bf16_supported(),
            logging_steps     = 1,
            output_dir        = output_dir,
            save_strategy     = "no",
            optim             = "adamw_8bit",
            warmup_ratio      = 0.1,
            lr_scheduler_type = "cosine",
        ),
    )

    log("Starting training...")
    total_steps = args.epochs * max(len(examples) // 2, 1)
    step_counter = [0]

    original_log = trainer.log
    def patched_log(logs, *a, **kw):
        step_counter[0] += 1
        pct = 40 + int(48 * step_counter[0] / max(total_steps, 1))
        progress(min(pct, 88))
        if "loss" in logs:
            log(f"  step {step_counter[0]}  loss={logs['loss']:.4f}")
        original_log(logs, *a, **kw)
    trainer.log = patched_log

    trainer.train()
    progress(88)

    log("Saving LoRA adapter...")
    model.save_pretrained(output_dir)
    tokenizer.save_pretrained(output_dir)
    log(f"Adapter saved → {output_dir}")
    progress(90)

except ImportError as e:
    log(f"ERROR: Missing package — {e}")
    log("Install: pip install unsloth transformers peft datasets trl torch")
    sys.exit(1)
except Exception as e:
    log(f"ERROR: {e}")
    sys.exit(1)
